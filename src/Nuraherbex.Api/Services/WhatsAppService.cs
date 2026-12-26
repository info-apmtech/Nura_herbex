using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Nuraherbex.Api.Data;
using Nuraherbex.Api.Options;
using Nuraherbex.Shared.Models;

namespace Nuraherbex.Api.Services;

/// <summary>
/// WhatsApp Business Cloud API integration:
///  - webhook verification handshake + X-Hub-Signature-256 validation
///  - inbound message / delivery-status ingestion
///  - outbound text + template messages (order updates)
/// </summary>
public partial class WhatsAppService(
    NuraDbContext db,
    HttpClient http,
    LeadService leads,
    IOptions<WhatsAppOptions> options,
    ILogger<WhatsAppService> log,
    IConfiguration? config = null,
    Microsoft.Extensions.Hosting.IHostEnvironment? env = null,
    MessageTemplateService? templates = null)
{
    private readonly WhatsAppOptions _o = options.Value;
    private bool IsMidFit => ProjectConfig.IsMidFit(config?["ProjectName"]);

    // ---------------------------------------------------------------------
    // Webhook verification (GET)
    // ---------------------------------------------------------------------

    /// <summary>
    /// Meta calls GET with hub.mode, hub.verify_token and hub.challenge when you save the webhook.
    /// We must echo hub.challenge (plain text, HTTP 200) iff the verify token matches.
    /// Uses MidFit_WhatsApp when ProjectName is MidFit, otherwise WhatsApp.
    /// </summary>
    public bool TryVerifyHandshake(string? mode, string? verifyToken, out bool misconfigured)
    {
        var tokens = new List<string>();
        if (!string.IsNullOrWhiteSpace(_o.VerifyToken)) tokens.Add(_o.VerifyToken.Trim());
        if (config != null)
        {
            var section = IsMidFit ? "MidFit_WhatsApp" : "WhatsApp";
            var verify = config[$"{section}:VerifyToken"];
            if (!string.IsNullOrWhiteSpace(verify)) tokens.Add(verify.Trim());
            var webhookVerify = config[$"{section}:WebhookVerifyToken"];
            if (!string.IsNullOrWhiteSpace(webhookVerify)) tokens.Add(webhookVerify.Trim());
        }

        misconfigured = tokens.Count == 0;
        if (misconfigured || !string.Equals(mode, "subscribe", StringComparison.OrdinalIgnoreCase)) return false;
        if (string.IsNullOrWhiteSpace(verifyToken)) return false;

        var supplied = verifyToken.Trim();
        return tokens.Distinct(StringComparer.Ordinal).Any(t => FixedTimeEquals(supplied, t));
    }

    // ---------------------------------------------------------------------
    // Signature validation (POST)
    // ---------------------------------------------------------------------

    /// <summary>Validates <c>X-Hub-Signature-256: sha256=&lt;hex&gt;</c> against HMAC-SHA256(AppSecret, rawBody).</summary>
    public bool IsSignatureValid(byte[] rawBody, string? signatureHeader)
    {
        var secrets = new List<string>();
        if (!string.IsNullOrWhiteSpace(_o.AppSecret)) secrets.Add(_o.AppSecret);
        if (config != null)
        {
            var section = IsMidFit ? "MidFit_WhatsApp" : "WhatsApp";
            var secret = config[$"{section}:AppSecret"];
            if (!string.IsNullOrWhiteSpace(secret)) secrets.Add(secret);
        }
        if (secrets.Count == 0 || string.IsNullOrWhiteSpace(signatureHeader)) return false;
        const string prefix = "sha256=";
        if (!signatureHeader.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return false;

        byte[] received;
        try { received = Convert.FromHexString(signatureHeader[prefix.Length..]); }
        catch (FormatException) { return false; }

        return secrets.Distinct(StringComparer.Ordinal).Any(secret =>
        {
            var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), rawBody);
            return CryptographicOperations.FixedTimeEquals(expected, received);
        });
    }

    public bool HasAppSecret => !string.IsNullOrWhiteSpace(_o.AppSecret)
        || !string.IsNullOrWhiteSpace(config?[IsMidFit ? "MidFit_WhatsApp:AppSecret" : "WhatsApp:AppSecret"]);

    private static bool FixedTimeEquals(string a, string b)
    {
        var x = Encoding.UTF8.GetBytes(a);
        var y = Encoding.UTF8.GetBytes(b);
        return x.Length == y.Length && CryptographicOperations.FixedTimeEquals(x, y);
    }

    // ---------------------------------------------------------------------
    // Inbound processing
    // ---------------------------------------------------------------------

    public async Task ProcessWebhookAsync(string rawJson)
    {
        using var doc = JsonDocument.Parse(rawJson);
        if (!doc.RootElement.TryGetProperty("entry", out var entries)) return;

        foreach (var entry in entries.EnumerateArray())
        {
            if (!entry.TryGetProperty("changes", out var changes)) continue;
            foreach (var change in changes.EnumerateArray())
            {
                if (!change.TryGetProperty("value", out var value)) continue;

                var names = new Dictionary<string, string>();
                if (value.TryGetProperty("contacts", out var contacts))
                    foreach (var c in contacts.EnumerateArray())
                        if (c.TryGetProperty("wa_id", out var wa) && c.TryGetProperty("profile", out var prof) && prof.TryGetProperty("name", out var n))
                            names[wa.GetString() ?? ""] = n.GetString() ?? "";

                if (value.TryGetProperty("messages", out var messages))
                    foreach (var m in messages.EnumerateArray())
                        await HandleInboundMessageAsync(m, names);

                if (value.TryGetProperty("statuses", out var statuses))
                    foreach (var s in statuses.EnumerateArray())
                        await HandleStatusAsync(s);
            }
        }
        await db.SaveChangesAsync();
    }

    private async Task HandleInboundMessageAsync(JsonElement m, Dictionary<string, string> names)
    {
        var id = m.GetProperty("id").GetString() ?? "";
        var from = m.GetProperty("from").GetString() ?? "";
        var type = m.TryGetProperty("type", out var t) ? t.GetString() ?? "text" : "text";

        // A reaction is not a new message: show the emoji on the message it was left on.
        if (type == "reaction") { await ApplyReactionAsync(m); return; }

        if (await db.WhatsAppMessages.AnyAsync(x => x.WaMessageId == id && x.Direction == "inbound")) return; // Meta retries; stay idempotent

        // Photos, stickers, videos, voice notes and documents carry a media id (downloaded below) and an optional caption.
        string? mediaId = null, mediaMime = null, mediaName = null;
        string? caption = null;
        if (Mapping.MediaTypes.Contains(type) && m.TryGetProperty(type, out var media) && media.ValueKind == JsonValueKind.Object)
        {
            mediaId = media.TryGetProperty("id", out var mid) ? mid.GetString() : null;
            mediaMime = media.TryGetProperty("mime_type", out var mm) ? mm.GetString() : null;
            mediaName = media.TryGetProperty("filename", out var fn) ? fn.GetString() : null;
            caption = media.TryGetProperty("caption", out var cap) ? cap.GetString() : null;
        }

        var body = type switch
        {
            "text" => m.GetProperty("text").GetProperty("body").GetString(),
            "button" => m.GetProperty("button").GetProperty("text").GetString(),
            "interactive" => ExtractInteractive(m.GetProperty("interactive")),
            "location" => LocationText(m),
            "contacts" => ContactsText(m),
            "unsupported" => UnsupportedText(m),
            _ when Mapping.MediaTypes.Contains(type) => caption,
            _ => $"[{type}]",
        };

        // Click-to-WhatsApp ads attach a "referral" object (ad headline, source url/id) to the first message.
        string? referralJson = null, referralDetail = null;
        if (m.TryGetProperty("referral", out var referral) && referral.ValueKind == JsonValueKind.Object)
        {
            referralJson = referral.GetRawText();
            referralDetail = referral.TryGetProperty("headline", out var h) && !string.IsNullOrWhiteSpace(h.GetString()) ? h.GetString()
                : referral.TryGetProperty("source_url", out var u) ? u.GetString() : null;
        }

        var profileName = names.GetValueOrDefault(from);
        var lead = (await leads.UpsertFromWhatsAppAsync(from, profileName, body ?? Mapping.MessageLabel(type), referralJson, referralDetail)).Lead;

        var saved = new WhatsAppMessage
        {
            Direction = "inbound", WaMessageId = id, Phone = from, ProfileName = profileName,
            Type = type, Body = body, Status = "received", RawPayload = m.GetRawText(), LeadId = lead.Id,
            MediaId = mediaId, MediaMime = mediaMime, MediaName = mediaName,
        };
        db.WhatsAppMessages.Add(saved);
        await db.SaveChangesAsync();

        // Meta deletes media after about 30 days, so keep a copy now. A failure here never loses the message; the file is fetched again when someone opens it.
        if (mediaId is not null)
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(8));
            await DownloadMediaAsync(saved, cts.Token);
        }

        if (LeadService.IsStopKeyword(body))
        {
            var isMidFit = ProjectConfig.IsMidFit(config?["ProjectName"]);
            var stopReply = isMidFit
                ? "You have been unsubscribed from Medfits messages. Reply START any time to opt back in. 💪"
                : "You have been unsubscribed from Nura Herbex messages. Reply START any time to opt back in. 🌿";
            if (_o.CanSend) await SendTextAsync(from, stopReply);
            return;
        }

        MessageTemplatesSettings? templateSettings = null;
        if (templates is not null)
        {
            try { templateSettings = await templates.GetAsync(); }
            catch (Exception ex) { log.LogWarning(ex, "[WhatsApp] Could not load message template settings"); }
        }

        var sentAway = false;
        if (_o.CanSend)
        {
            try
            {
                if (await leads.AfterHoursReplyAsync(lead) is { } away)
                {
                    sentAway = await SendTextAsync(from, away, null, "auto");
                    if (sentAway && !IsMidFit && templateSettings is { AutoReplyImageEnabled: true, AutoReplyImageAlsoAfterHours: true })
                        await SendAutoReplyExtraImageAsync(from, templateSettings, caption: null);
                }
            }
            catch (Exception ex) { log.LogWarning(ex, "[WhatsApp] After-hours reply failed for {Phone}", from); }
        }

        // The after-hours message already greeted them, so a greeting on top would be a second, redundant message.
        var greetingOnly = (body ?? "").Trim().ToLowerInvariant() is "hi" or "hello" or "hey" or "help";
        var allowAnyInbound = !IsMidFit && (templateSettings?.AutoReplyOnAnyMessage ?? false) && !sentAway;
        if (_o.AutoReplyEnabled && _o.CanSend && type is "text" or "button" or "interactive" && (!(sentAway && greetingOnly) || allowAnyInbound))
        {
            try { await AutoReplyAsync(from, body ?? "", lead, sentAway, templateSettings); }
            catch (Exception ex) { log.LogWarning(ex, "[WhatsApp] Auto-reply failed for {Phone}", from); }
        }
    }

    private async Task ApplyReactionAsync(JsonElement m)
    {
        if (!m.TryGetProperty("reaction", out var r) || !r.TryGetProperty("message_id", out var mid)) return;
        var target = mid.GetString();
        if (string.IsNullOrEmpty(target)) return;
        var emoji = r.TryGetProperty("emoji", out var e) ? e.GetString() : null; // no emoji = the reaction was removed
        var msg = await db.WhatsAppMessages.FirstOrDefaultAsync(x => x.WaMessageId == target);
        if (msg is null) return;
        msg.Reaction = string.IsNullOrWhiteSpace(emoji) ? null : emoji.Length > 16 ? emoji[..16] : emoji;
        await db.SaveChangesAsync();
    }

    /// <summary>Meta sends type "unsupported" (error 131051) when it cannot pass the content on; say so instead of showing a bare tag.</summary>
    private static string UnsupportedText(JsonElement m)
    {
        string? why = null;
        if (m.TryGetProperty("errors", out var errs) && errs.ValueKind == JsonValueKind.Array && errs.GetArrayLength() > 0)
        {
            var e = errs[0];
            why = e.TryGetProperty("details", out var d) && !string.IsNullOrWhiteSpace(d.GetString()) ? d.GetString()
                : e.TryGetProperty("title", out var t) ? t.GetString() : null;
        }
        return "WhatsApp could not deliver this message's content" + (string.IsNullOrWhiteSpace(why) ? "." : $" ({why}).") + " Ask the customer to send it again, or as a document.";
    }

    /// <summary>A shared contact card: show who it is and their numbers instead of a bare "[contacts]".</summary>
    private static string ContactsText(JsonElement m)
    {
        if (!m.TryGetProperty("contacts", out var arr) || arr.ValueKind != JsonValueKind.Array) return "[contact shared]";
        var lines = new List<string>();
        foreach (var c in arr.EnumerateArray())
        {
            var name = c.TryGetProperty("name", out var n) && n.TryGetProperty("formatted_name", out var f) ? f.GetString() : null;
            var phones = c.TryGetProperty("phones", out var ps) && ps.ValueKind == JsonValueKind.Array
                ? ps.EnumerateArray().Select(p => p.TryGetProperty("phone", out var v) ? v.GetString() : null).Where(v => !string.IsNullOrWhiteSpace(v)).ToList()
                : [];
            lines.Add($"Contact: {(string.IsNullOrWhiteSpace(name) ? "(no name)" : name)}{(phones.Count > 0 ? " - " + string.Join(", ", phones) : "")}");
        }
        return lines.Count == 0 ? "[contact shared]" : string.Join("\n", lines);
    }

    private static string LocationText(JsonElement m)
    {
        if (!m.TryGetProperty("location", out var l)) return "[location shared]";
        var lat = l.TryGetProperty("latitude", out var la) ? la.GetDouble() : (double?)null;
        var lng = l.TryGetProperty("longitude", out var lo) ? lo.GetDouble() : (double?)null;
        var name = l.TryGetProperty("name", out var n) ? n.GetString() : null;
        var address = l.TryGetProperty("address", out var a) ? a.GetString() : null;
        var label = string.Join(", ", new[] { name, address }.Where(x => !string.IsNullOrWhiteSpace(x)));
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        return lat is null || lng is null ? "[location shared]"
            : $"Location: {label}{(label.Length > 0 ? " - " : "")}https://maps.google.com/?q={lat.Value.ToString(inv)},{lng.Value.ToString(inv)}";
    }

    // ---------------------------------------------------------------------
    // Customer media (photos, stickers, voice notes, documents)
    // ---------------------------------------------------------------------

    /// <summary>WhatsApp allows documents up to 100 MB (photos, video and voice notes are smaller), so keep whatever a customer can send.</summary>
    private const long MaxMediaBytes = 100L * 1024 * 1024;

    public string MediaDirectory => string.IsNullOrWhiteSpace(_o.MediaPath)
        ? Path.Combine(env?.ContentRootPath ?? AppContext.BaseDirectory, "App_Data", "whatsapp-media")
        : _o.MediaPath;

    private static bool IsMetaHost(Uri u) =>
        u.Scheme == Uri.UriSchemeHttps && (u.Host.EndsWith(".fbsbx.com") || u.Host.EndsWith(".facebook.com") || u.Host.EndsWith(".whatsapp.net") || u.Host.EndsWith(".fbcdn.net") || u.Host.EndsWith(".whatsapp.com"));

    private static string ExtensionFor(string? mime, string? fileName)
    {
        var fromName = Path.GetExtension(fileName ?? "");
        if (fromName is { Length: > 1 and <= 8 } && fromName.Skip(1).All(char.IsLetterOrDigit)) return fromName.ToLowerInvariant();
        return (mime ?? "").Split(';')[0].Trim().ToLowerInvariant() switch
        {
            "image/jpeg" => ".jpg", "image/png" => ".png", "image/webp" => ".webp", "image/gif" => ".gif",
            "video/mp4" => ".mp4", "video/3gpp" => ".3gp", "audio/ogg" => ".ogg", "audio/mpeg" => ".mp3", "audio/aac" => ".aac",
            "audio/amr" => ".amr", "audio/mp4" => ".m4a", "application/pdf" => ".pdf",
            _ => ".bin",
        };
    }

    /// <summary>Fetches the customer's file from Meta and keeps it on disk. Safe to call again: returns true if the file is already stored.</summary>
    public async Task<bool> DownloadMediaAsync(WhatsAppMessage msg, CancellationToken ct = default)
    {
        if (msg.MediaId is null) return false;
        if (msg.MediaFile is not null && File.Exists(Path.Combine(MediaDirectory, Path.GetFileName(msg.MediaFile)))) return true;
        if (!_o.CanSend) return false;
        try
        {
            using var metaReq = new HttpRequestMessage(HttpMethod.Get, $"https://graph.facebook.com/{_o.ApiVersion}/{Uri.EscapeDataString(msg.MediaId)}");
            metaReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _o.AccessToken);
            using var metaRes = await http.SendAsync(metaReq, ct);
            if (!metaRes.IsSuccessStatusCode)
            {
                log.LogWarning("[WhatsApp] Media lookup for message {Id} failed with HTTP {Status}", msg.Id, (int)metaRes.StatusCode);
                return false;
            }
            using var info = JsonDocument.Parse(await metaRes.Content.ReadAsStringAsync(ct));
            var url = info.RootElement.TryGetProperty("url", out var u) ? u.GetString() : null;
            var mime = info.RootElement.TryGetProperty("mime_type", out var mt) ? mt.GetString() : null;
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || !IsMetaHost(uri)) { log.LogWarning("[WhatsApp] Media url for message {Id} was not a Meta address", msg.Id); return false; }
            if (info.RootElement.TryGetProperty("file_size", out var fs) && fs.TryGetInt64(out var size) && size > MaxMediaBytes) return false;
            using var fileReq = new HttpRequestMessage(HttpMethod.Get, uri);
            fileReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _o.AccessToken);
            using var fileRes = await http.SendAsync(fileReq, ct);
            if (!fileRes.IsSuccessStatusCode) { log.LogWarning("[WhatsApp] Media download for message {Id} failed with HTTP {Status}", msg.Id, (int)fileRes.StatusCode); return false; }
            Directory.CreateDirectory(MediaDirectory);
            var name = $"{msg.Id}{ExtensionFor(mime ?? msg.MediaMime, msg.MediaName)}";
            var target = Path.Combine(MediaDirectory, name);
            var partial = target + ".part";
            long written = 0;
            try
            {
                // Streamed to disk (not held in memory) because documents and videos can be tens of megabytes.
                await using (var src = await fileRes.Content.ReadAsStreamAsync(ct))
                await using (var dst = File.Create(partial))
                {
                    var buf = new byte[81920]; int n;
                    while ((n = await src.ReadAsync(buf, ct)) > 0)
                    {
                        written += n;
                        if (written > MaxMediaBytes) { log.LogWarning("[WhatsApp] Media for message {Id} is larger than {Max} MB; not stored", msg.Id, MaxMediaBytes / 1024 / 1024); break; }
                        await dst.WriteAsync(buf.AsMemory(0, n), ct);
                    }
                }
                if (written == 0 || written > MaxMediaBytes) { File.Delete(partial); return false; }
                File.Move(partial, target, overwrite: true);
            }
            catch { try { File.Delete(partial); } catch { /* nothing to clean */ } throw; }
            msg.MediaMime = mime ?? msg.MediaMime;
            msg.MediaFile = name;
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (OperationCanceledException) { return false; }
        catch (Exception ex)
        {
            log.LogWarning(ex, "[WhatsApp] Could not download media for message {Id}", msg.Id);
            return false;
        }
    }

    private static string? ExtractInteractive(JsonElement i) =>
        i.TryGetProperty("button_reply", out var b) ? b.GetProperty("title").GetString()
        : i.TryGetProperty("list_reply", out var l) ? l.GetProperty("title").GetString() : null;

    private async Task HandleStatusAsync(JsonElement s)
    {
        var id = s.GetProperty("id").GetString() ?? "";
        var status = s.GetProperty("status").GetString() ?? "";
        var msg = await db.WhatsAppMessages.FirstOrDefaultAsync(x => x.WaMessageId == id && x.Direction == "outbound");
        if (msg is null) return;
        msg.Status = status; // sent | delivered | read | failed
        if (status == "failed" && s.TryGetProperty("errors", out var errs) && errs.GetArrayLength() > 0)
        {
            log.LogWarning("[WhatsApp] Message {Id} failed: {Err}", id, errs[0].GetRawText());
            msg.RawPayload = errs[0].GetRawText();
            await NotifyFailureAsync("WhatsApp message could not be delivered", $"WhatsApp reported a delivery failure to +{msg.Phone}. Open the WhatsApp log to see which messages failed.");
        }
    }

    // ---------------------------------------------------------------------
    // Auto-reply: "NH-123456" or "track" returns the live order status
    // ---------------------------------------------------------------------

    [GeneratedRegex(@"\b\d{14}\b|NH-[0-9A-F]{6,32}", RegexOptions.IgnoreCase)]
    private static partial Regex OrderIdRegex();

    /// <summary>
    /// Leads get a professional greeting and never order tracking. A paying customer can send "track" while an order is on its way
    /// (once it is delivered they get a short note instead). Typing an order id always returns that order, as before.
    /// </summary>
    private async Task AutoReplyAsync(string phone, string text, Lead lead, bool sentAway = false, MessageTemplatesSettings? settings = null)
    {
        var lowered = text.Trim().ToLowerInvariant();
        var match = OrderIdRegex().Match(text);
        if (match.Success)
        {
            var oid = match.Value.ToUpperInvariant();
            var byId = await db.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == oid);
            if (byId is not null) await SendTextAsync(phone, BuildStatusText(byId), byId.Id);
            return;
        }

        var wantsTrack = lowered is "track" or "status" or "order" or "my order" or "where is my order";
        var wantsGreeting = lowered is "hi" or "hello" or "hey" or "help";

        var who = await leads.AudienceAsync(lead);
        if (wantsTrack && who.IsCustomer)
        {
            if (who.OpenOrder is { } open) { await SendTextAsync(phone, BuildStatusText(open), open.Id); return; }
            if (who.LatestOrder is { } last && await leads.DeliveredReplyAsync(lead, last) is { } delivered) { await SendTextAsync(phone, delivered, last.Id); return; }
        }

        if (sentAway) return;

        var triggerGreeting = wantsGreeting;
        if (!triggerGreeting && !IsMidFit && (settings?.AutoReplyOnAnyMessage ?? false))
        {
            var since = DateTime.UtcNow.AddHours(-12);
            var recentAuto = await db.WhatsAppMessages.AsNoTracking()
                .AnyAsync(m => m.LeadId == lead.Id && m.Direction == "outbound" && m.SentBy == "auto" && m.CreatedAt >= since);
            triggerGreeting = !recentAuto;
        }

        if (!triggerGreeting) return;

        if (await leads.GreetingAsync(lead) is not { } greeting) return;

        if (!IsMidFit && settings is { AutoReplyImageEnabled: true }
            && (!string.IsNullOrWhiteSpace(settings.AutoReplyImageUrl) || !string.IsNullOrWhiteSpace(settings.AutoReplyImageTemplateName)))
        {
            await SendGreetingWithImageAsync(phone, greeting, settings);
        }
        else
        {
            await SendTextAsync(phone, greeting, null, "auto");
        }
    }

    private async Task SendGreetingWithImageAsync(string phone, string greeting, MessageTemplatesSettings settings)
    {
        var hasImageUrl = !string.IsNullOrWhiteSpace(settings.AutoReplyImageUrl);
        var hasTemplate = !string.IsNullOrWhiteSpace(settings.AutoReplyImageTemplateName);

        if (hasTemplate)
        {
            await SendTextAsync(phone, greeting, null, "auto");
            var tplName = settings.AutoReplyImageTemplateName!.Trim();
            var tplOk = await SendTemplateAsync(
                phone,
                tplName,
                [],
                sentBy: "auto",
                preview: $"[template:{tplName}]",
                headerImageUrl: hasImageUrl ? settings.AutoReplyImageUrl!.Trim() : null,
                languageCode: settings.AutoReplyImageTemplateLanguage);
            if (!tplOk && hasImageUrl)
            {
                // If Meta template uses a static media header saved in Meta Manager, retry without dynamic header parameter.
                tplOk = await SendTemplateAsync(
                    phone,
                    tplName,
                    [],
                    sentBy: "auto",
                    preview: $"[template:{tplName}]",
                    headerImageUrl: null,
                    languageCode: settings.AutoReplyImageTemplateLanguage);
            }
            if (!tplOk && hasImageUrl)
                await SendImageAsync(phone, settings.AutoReplyImageUrl!.Trim(), caption: null, sentBy: "auto");
            return;
        }

        if (hasImageUrl)
        {
            var imgOk = await SendImageAsync(phone, settings.AutoReplyImageUrl!.Trim(), caption: greeting, sentBy: "auto");
            if (!imgOk) await SendTextAsync(phone, greeting, null, "auto");
            return;
        }

        await SendTextAsync(phone, greeting, null, "auto");
    }

    private async Task SendAutoReplyExtraImageAsync(string phone, MessageTemplatesSettings settings, string? caption)
    {
        var hasImageUrl = !string.IsNullOrWhiteSpace(settings.AutoReplyImageUrl);
        var hasTemplate = !string.IsNullOrWhiteSpace(settings.AutoReplyImageTemplateName);

        if (hasTemplate)
        {
            var tplName = settings.AutoReplyImageTemplateName!.Trim();
            var tplOk = await SendTemplateAsync(
                phone,
                tplName,
                [],
                sentBy: "auto",
                preview: $"[template:{tplName}]",
                headerImageUrl: hasImageUrl ? settings.AutoReplyImageUrl!.Trim() : null,
                languageCode: settings.AutoReplyImageTemplateLanguage);
            if (!tplOk && hasImageUrl)
            {
                tplOk = await SendTemplateAsync(
                    phone,
                    tplName,
                    [],
                    sentBy: "auto",
                    preview: $"[template:{tplName}]",
                    headerImageUrl: null,
                    languageCode: settings.AutoReplyImageTemplateLanguage);
            }
            if (!tplOk && hasImageUrl)
                await SendImageAsync(phone, settings.AutoReplyImageUrl!.Trim(), caption: caption, sentBy: "auto");
            return;
        }

        if (hasImageUrl)
            await SendImageAsync(phone, settings.AutoReplyImageUrl!.Trim(), caption: caption, sentBy: "auto");
    }

    public static string BuildStatusText(Order o)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"📦 *Order {o.Id}*");
        sb.AppendLine($"Status: *{o.DeliveryStatus}*");
        sb.AppendLine($"Total: ₹{o.TotalAmount:N0} ({(o.PaymentMethod == OrderPaymentMethod.Cod ? "Cash on Delivery" : o.PaymentStatus.ToCode())})");
        if (!string.IsNullOrWhiteSpace(o.ShiprocketAwb) && !o.ShiprocketAwb.StartsWith("SR-PENDING-"))
            sb.AppendLine($"Courier: {o.ShiprocketCourier} · AWB {o.ShiprocketAwb}");
        return sb.ToString().TrimEnd();
    }

    // ---------------------------------------------------------------------
    // Outbound
    // ---------------------------------------------------------------------

    /// <summary>Normalises Indian numbers to E.164 digits without '+', e.g. 9876543210 → 919876543210.</summary>
    public string NormalizePhone(string phone)
    {
        var digits = new string((phone ?? "").Where(char.IsDigit).ToArray());
        if (digits.Length == 10) return _o.DefaultCountryCode + digits;
        if (digits.Length == 11 && digits[0] == '0') return _o.DefaultCountryCode + digits[1..];
        return digits;
    }

    public Task<bool> SendTextAsync(string phone, string text, string? orderId = null, string? sentBy = null) =>
        SendAsync(phone, new
        {
            messaging_product = "whatsapp", recipient_type = "individual", to = NormalizePhone(phone),
            type = "text", text = new { preview_url = false, body = text },
        }, "text", text, orderId, sentBy);

    public Task<bool> SendImageAsync(string phone, string imageUrl, string? caption = null, string? orderId = null, string? sentBy = null)
    {
        var media = new Dictionary<string, object?> { ["link"] = imageUrl };
        if (!string.IsNullOrWhiteSpace(caption)) media["caption"] = caption.Trim();
        var payload = new Dictionary<string, object?>
        {
            ["messaging_product"] = "whatsapp",
            ["recipient_type"] = "individual",
            ["to"] = NormalizePhone(phone),
            ["type"] = "image",
            ["image"] = media,
        };
        var body = string.IsNullOrWhiteSpace(caption) ? $"🖼️ {imageUrl}" : $"🖼️ {caption.Trim()}";
        return SendAsync(phone, payload, "image", body, orderId, sentBy);
    }

    /// <summary>
    /// Sends a library file as a WhatsApp document, video or image that Meta fetches from <paramref name="url"/> (it must be a public https link).
    /// Only allowed inside the 24-hour window, like any free-form message.
    /// </summary>
    public Task<bool> SendFileAsync(string phone, string kind, string url, string fileName, string? caption, string title, string? sentBy = null)
    {
        var type = kind == LibraryKinds.Video ? "video" : kind == LibraryKinds.Image ? "image" : "document";
        var media = new Dictionary<string, object?> { ["link"] = url };
        if (type == "document") media["filename"] = fileName;
        if (!string.IsNullOrWhiteSpace(caption)) media["caption"] = caption.Trim();
        var payload = new Dictionary<string, object?>
        {
            ["messaging_product"] = "whatsapp", ["recipient_type"] = "individual", ["to"] = NormalizePhone(phone), ["type"] = type, [type] = media,
        };
        var body = $"📎 {title} ({LibraryKinds.Label(kind)})" + (string.IsNullOrWhiteSpace(caption) ? "" : "\n" + caption.Trim());
        return SendAsync(phone, payload, "file", body, null, sentBy);
    }

    /// <param name="preview">The message as the customer reads it, shown in the chat. Without it the chat shows the values.</param>
    public Task<bool> SendTemplateAsync(
        string phone,
        string template,
        IEnumerable<string> bodyParams,
        string? orderId = null,
        string? sentBy = null,
        string? preview = null,
        string? headerImageUrl = null,
        string? languageCode = null)
    {
        var components = new List<object>();
        if (!string.IsNullOrWhiteSpace(headerImageUrl))
        {
            components.Add(new
            {
                type = "header",
                parameters = new object[]
                {
                    new { type = "image", image = new { link = headerImageUrl.Trim() } },
                },
            });
        }
        var bodyList = bodyParams.ToList();
        if (bodyList.Count > 0)
        {
            components.Add(new
            {
                type = "body",
                parameters = bodyList.Select(p => (object)new { type = "text", text = p }).ToArray(),
            });
        }

        var tpl = new Dictionary<string, object?>
        {
            ["name"] = template,
            ["language"] = new { code = string.IsNullOrWhiteSpace(languageCode) ? _o.TemplateLanguage : languageCode.Trim() },
        };
        if (components.Count > 0) tpl["components"] = components;

        return SendAsync(phone, new
        {
            messaging_product = "whatsapp",
            to = NormalizePhone(phone),
            type = "template",
            template = tpl,
        }, "template", $"[template:{template}] {preview ?? string.Join(" | ", bodyList)}", orderId, sentBy);
    }

    // ---------------------------------------------------------------------
    // Monthly sending limit (admin-controlled)
    // ---------------------------------------------------------------------

    private const string KeyCostTemplate = "whatsapp.costTemplate", KeyCostText = "whatsapp.costText", KeyBudget = "whatsapp.monthlyBudget";
    private const string KeyLimit = "whatsapp.monthlyLimit", KeyWarnPercent = "whatsapp.warnPercent", KeyWarnedMonth = "whatsapp.warnedMonth", KeyReachedMonth = "whatsapp.reachedMonth";

    /// <summary>Why the last send did not go out, when the reason is something staff can act on (for example the monthly limit).</summary>
    public string? LastError { get; private set; }

    /// <summary>True when the last send was refused because the monthly limit is used up.</summary>
    public bool LimitReached { get; private set; }

    private async Task<string?> GetSettingAsync(string key) => (await db.SiteSettings.AsNoTracking().FirstOrDefaultAsync(s => s.Key == key))?.Value;

    private async Task SetSettingAsync(string key, string value)
    {
        var row = await db.SiteSettings.FirstOrDefaultAsync(s => s.Key == key);
        if (row is null) db.SiteSettings.Add(new SiteSetting { Key = key, Value = value });
        else { row.Value = value; row.UpdatedAt = DateTime.UtcNow; }
    }

    /// <summary>The current Indian calendar month as UTC bounds plus a label such as "October 2026".</summary>
    private static (DateTime Start, DateTime End, string Label) MonthRange()
    {
        var ist = FollowUpService.IstNow;
        var start = new DateTime(ist.Year, ist.Month, 1);
        return (FollowUpService.ToUtc(start), FollowUpService.ToUtc(start.AddMonths(1)), ist.ToString("MMMM yyyy", System.Globalization.CultureInfo.InvariantCulture));
    }

    public async Task<WhatsAppLimitDto> GetLimitStatusAsync()
    {
        var (start, end, label) = MonthRange();
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        var limit = int.TryParse(await GetSettingAsync(KeyLimit), out var l) ? Math.Max(0, l) : 0;
        var warn = int.TryParse(await GetSettingAsync(KeyWarnPercent), out var w) ? Math.Clamp(w, 1, 100) : 80;
        var costTemplate = decimal.TryParse(await GetSettingAsync(KeyCostTemplate), System.Globalization.NumberStyles.Number, inv, out var ct) ? Math.Max(0, ct) : 0m;
        var costText = decimal.TryParse(await GetSettingAsync(KeyCostText), System.Globalization.NumberStyles.Number, inv, out var cx) ? Math.Max(0, cx) : 0m;
        var budget = decimal.TryParse(await GetSettingAsync(KeyBudget), System.Globalization.NumberStyles.Number, inv, out var b) ? Math.Max(0, b) : 0m;

        var rows = await db.WhatsAppMessages.AsNoTracking().Where(m => m.Direction == "outbound" && m.CreatedAt >= start && m.CreatedAt < end)
            .Select(m => new { m.Type, m.Status }).ToListAsync();
        // Failed attempts never reached the customer, so they use neither the allowance nor the budget.
        var delivered = rows.Where(r => r.Status != "failed").ToList();
        var used = delivered.Count;
        var templates = delivered.Count(r => r.Type == "template");
        var texts = used - templates;
        var spent = templates * costTemplate + texts * costText;

        var msgPct = limit == 0 ? 0 : (int)Math.Min(100, Math.Round(100.0 * used / limit));
        var spendPct = budget == 0 ? 0 : (int)Math.Min(100, Math.Round(100.0 * (double)spent / (double)budget));
        var percent = Math.Max(msgPct, spendPct);
        var reached = (limit > 0 && used >= limit) || (budget > 0 && spent >= budget);
        return new WhatsAppLimitDto
        {
            Success = true, Limit = limit, Used = used, Remaining = limit == 0 ? 0 : Math.Max(0, limit - used), Percent = percent, WarnPercent = warn, Month = label,
            Reached = reached, Warning = !reached && ((limit > 0 && msgPct >= warn) || (budget > 0 && spendPct >= warn)),
            CostTemplate = costTemplate, CostText = costText, Budget = budget, Spent = spent, SpentPercent = spendPct,
            BudgetRemaining = budget == 0 ? 0 : Math.Max(0, budget - spent), TemplateCount = templates, TextCount = texts,
            DeliveredCount = rows.Count(r => r.Status is "delivered" or "read"), ReadCount = rows.Count(r => r.Status == "read"), FailedCount = rows.Count(r => r.Status == "failed"),
            LimitHit = limit > 0 && used >= limit, BudgetHit = budget > 0 && spent >= budget,
        };
    }

    public async Task SaveLimitAsync(WhatsAppLimitRequest r)
    {
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        await SetSettingAsync(KeyLimit, Math.Clamp(r.Limit, 0, 10_000_000).ToString(inv));
        await SetSettingAsync(KeyWarnPercent, Math.Clamp(r.WarnPercent, 1, 100).ToString(inv));
        await SetSettingAsync(KeyCostTemplate, Math.Clamp(r.CostTemplate, 0m, 10_000m).ToString(inv));
        await SetSettingAsync(KeyCostText, Math.Clamp(r.CostText, 0m, 10_000m).ToString(inv));
        await SetSettingAsync(KeyBudget, Math.Clamp(r.Budget, 0m, 100_000_000m).ToString(inv));
        // New allowances start a fresh round of warnings.
        await SetSettingAsync(KeyWarnedMonth, "");
        await SetSettingAsync(KeyReachedMonth, "");
        await db.SaveChangesAsync();
    }

    public async Task<bool> IsLimitReachedAsync() => (await GetLimitStatusAsync()).Reached;

    private void NotifyAdmins(string title, string body) =>
        db.Notifications.Add(new Notification { EmployeeId = null, Kind = "warning", Title = title, Body = body, Link = "/admin/whatsapp" });

    private static string UsageText(WhatsAppLimitDto s)
    {
        var parts = new List<string>();
        if (s.Limit > 0) parts.Add($"{s.Used} of {s.Limit} messages");
        if (s.Budget > 0) parts.Add($"₹{s.Spent:N2} of ₹{s.Budget:N2} budget");
        return string.Join(" and ", parts) + $" used for {s.Month}";
    }

    /// <summary>Tells every administrator once per month when usage (messages or rupees) passes the warning level, and once when a limit is hit.</summary>
    private async Task RaiseLimitNoticesAsync(WhatsAppLimitDto s)
    {
        if (s.Limit <= 0 && s.Budget <= 0) return;
        if (s.Reached && await GetSettingAsync(KeyReachedMonth) != s.Month)
        {
            var what = s.BudgetHit && s.LimitHit ? "message limit and budget reached" : s.BudgetHit ? "monthly budget reached" : "monthly limit reached";
            NotifyAdmins($"WhatsApp {what}", $"{UsageText(s)}. Sending is paused until next month or until you raise the allowance.");
            await SetSettingAsync(KeyReachedMonth, s.Month);
            await SetSettingAsync(KeyWarnedMonth, s.Month);
            await db.SaveChangesAsync();
        }
        else if (s.Warning && await GetSettingAsync(KeyWarnedMonth) != s.Month)
        {
            NotifyAdmins($"WhatsApp usage at {s.Percent}%", $"{UsageText(s)}. Sending pauses when the allowance runs out.");
            await SetSettingAsync(KeyWarnedMonth, s.Month);
            await db.SaveChangesAsync();
        }
    }

    /// <summary>One notification per ten minutes is enough when several messages fail together.</summary>
    private async Task NotifyFailureAsync(string title, string body)
    {
        var since = DateTime.UtcNow.AddMinutes(-10);
        if (await db.Notifications.AnyAsync(n => n.EmployeeId == null && n.Kind == "warning" && n.Title == title && n.CreatedAt >= since)) return;
        NotifyAdmins(title, body);
        await db.SaveChangesAsync();
    }

    private async Task<bool> WithinLimitAsync()
    {
        var s = await GetLimitStatusAsync();
        if (!s.Reached) return true;
        LimitReached = true;
        LastError = s.BudgetHit && !s.LimitHit
            ? $"The monthly WhatsApp budget of ₹{s.Budget:N2} has been used for {s.Month}. Sending resumes next month, or an administrator can raise the budget."
            : $"The monthly WhatsApp limit of {s.Limit} messages has been reached for {s.Month}. Sending resumes next month, or an administrator can raise the limit.";
        log.LogWarning("[WhatsApp] Monthly allowance reached ({Used} messages, ₹{Spent}); outbound skipped", s.Used, s.Spent);
        await RaiseLimitNoticesAsync(s);
        return false;
    }

    private async Task<bool> SendAsync(string phone, object payload, string type, string logBody, string? orderId, string? sentBy)
    {
        LastError = null; LimitReached = false;
        if (!_o.CanSend)
        {
            log.LogWarning("[WhatsApp] Access token / phone number id not configured — outbound skipped");
            LastError = "WhatsApp is not configured on the server (access token or phone number id missing).";
            return false;
        }
        if (!await WithinLimitAsync()) return false;

        using var req = new HttpRequestMessage(HttpMethod.Post, $"https://graph.facebook.com/{_o.ApiVersion}/{_o.PhoneNumberId}/messages")
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json"),
        };
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _o.AccessToken);

        try
        {
            using var res = await http.SendAsync(req);
            var text = await res.Content.ReadAsStringAsync();
            string? waId = null;
            if (res.IsSuccessStatusCode)
            {
                using var d = JsonDocument.Parse(text);
                waId = d.RootElement.GetProperty("messages")[0].GetProperty("id").GetString();
            }
            else log.LogWarning("[WhatsApp] Send failed {Status}: {Body}", (int)res.StatusCode, text);

            var leadId = await leads.RecordOutboundAsync(phone);
            db.WhatsAppMessages.Add(new WhatsAppMessage
            {
                Direction = "outbound", WaMessageId = waId ?? $"failed-{Guid.NewGuid():N}", Phone = NormalizePhone(phone),
                Type = type, Body = logBody, Status = res.IsSuccessStatusCode ? "sent" : "failed", OrderId = orderId, LeadId = leadId, SentBy = sentBy ?? "system",
                RawPayload = res.IsSuccessStatusCode ? null : (text.Length > 4000 ? text[..4000] : text),
            });
            await db.SaveChangesAsync();
            if (res.IsSuccessStatusCode) await RaiseLimitNoticesAsync(await GetLimitStatusAsync());
            else
            {
                LastError = WhatsAppErrors.Friendly(text, (int)res.StatusCode);
                await NotifyFailureAsync("WhatsApp message failed to send", $"A message to +{NormalizePhone(phone)} was rejected: {LastError}");
            }
            return res.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "[WhatsApp] Send exception");
            LastError = "WhatsApp could not be reached. Check the server connection and try again.";
            return false;
        }
    }

    // ---------------------------------------------------------------------
    // Order lifecycle notifications
    // ---------------------------------------------------------------------

    public Task NotifyOrderConfirmedAsync(Order o) =>
        !string.IsNullOrWhiteSpace(_o.OrderConfirmationTemplate)
            ? SendTemplateAsync(o.CustomerPhone, _o.OrderConfirmationTemplate, [o.CustomerName.Split(' ')[0], o.Id, $"₹{o.TotalAmount:N0}"], o.Id)
            : SendTextAsync(o.CustomerPhone, IsMidFit
                ? $"✅ Hi {o.CustomerName.Split(' ')[0]}, your Medfits plan/order *{o.Id}* (₹{o.TotalAmount:N0}) is confirmed. Our team will message you shortly. 💪"
                : $"✅ Hi {o.CustomerName.Split(' ')[0]}, your Stamix™ order *{o.Id}* (₹{o.TotalAmount:N0}) is confirmed. We'll message you once it ships. 🌿", o.Id);

    public Task NotifyShippedAsync(Order o) =>
        !string.IsNullOrWhiteSpace(_o.OrderShippedTemplate)
            ? SendTemplateAsync(o.CustomerPhone, _o.OrderShippedTemplate, [o.CustomerName.Split(' ')[0], o.Id, o.ShiprocketCourier ?? "Courier", o.ShiprocketAwb ?? "-"], o.Id)
            : SendTextAsync(o.CustomerPhone, $"🚚 Your order *{o.Id}* is on its way via {o.ShiprocketCourier}. AWB: {o.ShiprocketAwb}", o.Id);

    public Task NotifyDeliveredAsync(Order o) =>
        !string.IsNullOrWhiteSpace(_o.OrderDeliveredTemplate)
            ? SendTemplateAsync(o.CustomerPhone, _o.OrderDeliveredTemplate, [o.CustomerName.Split(' ')[0], o.Id], o.Id)
            : SendTextAsync(o.CustomerPhone, IsMidFit
                ? $"🎉 Your Medfits order *{o.Id}* is complete! Enjoy your fitness journey — and we'd love your feedback! 💪"
                : $"🎉 Your Stamix™ order *{o.Id}* has been delivered. Enjoy — and we'd love your review!", o.Id);
}
