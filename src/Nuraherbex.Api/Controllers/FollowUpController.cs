using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nuraherbex.Api.Data;
using Nuraherbex.Api.Services;
using Nuraherbex.Shared.Models;

namespace Nuraherbex.Api.Controllers;

/// <summary>
/// Follow-up tasks, reminders and reports. Administrators see every employee's work; sales executives only their own.
/// </summary>
[ApiController]
[Route("api/admin")]
[Authorize(Roles = "admin,sales")]
public class FollowUpController(NuraDbContext db, FollowUpService followUps, WhatsAppService whatsapp, RightsService rights, IConfiguration config) : StaffControllerBase(rights)
{
    private readonly NuraDbContext _db = db;

    // ---- Tasks -------------------------------------------------------------------------

    /// <param name="scope">overdue | today | tomorrow | later | upcoming (tomorrow and later) | done | messages | sent | open (default: everything not done)</param>
    /// <param name="assignee">admin only: "unassigned", "me" or an employee id</param>
    /// <param name="category">no_answer | hot (or interested) | normal (default) | all</param>
    [HttpGet("followups")]
    public async Task<FollowUpListResponse> List([FromQuery] string? scope, [FromQuery] string? assignee, [FromQuery] string? type, [FromQuery] string? priority, [FromQuery] long? leadId, [FromQuery] string? category, [FromQuery] int take = 200)
    {
        var q = _db.FollowUps.AsNoTracking().AsQueryable();
        if (!CanAll("followups") && !CanAll("leads")) q = q.Where(f => f.AssignedToEmployeeId == MyId);
        else if (assignee == "unassigned") q = q.Where(f => f.AssignedToEmployeeId == null);
        else if (assignee == "me") q = q.Where(f => f.AssignedToEmployeeId == MyId);
        else if (long.TryParse(assignee, out var aid)) q = q.Where(f => f.AssignedToEmployeeId == aid);
        if (!string.IsNullOrWhiteSpace(type)) q = q.Where(f => f.Type == type);
        if (leadId is { } lid) q = q.Where(f => f.LeadId == lid);
        if (!string.IsNullOrWhiteSpace(priority) && LeadPriorities.TryParse(priority, out var prioEnum))
        {
            var pIds = await _db.Leads.AsNoTracking().Where(l => l.Priority == prioEnum).Select(l => l.Id).ToListAsync();
            q = q.Where(f => pIds.Contains(f.LeadId));
        }

        // Category filter: strict data separation between No Answer, Hot Leads, and Normal Follow-ups.
        if (leadId is null)
        {
            var cat = (category ?? "normal").Trim().ToLowerInvariant();
            if (cat == "no_answer")
            {
                // No Answer Follow Up: exclusively leads marked with No Answer status
                q = q.Where(f =>
                    (_db.Leads.Any(l => l.Id == f.LeadId && (l.Status == LeadStatus.NoAnswer || l.NoAnswerAttempts > 0) && l.Status != LeadStatus.Interested))
                    || (f.Title.StartsWith("Retry:") && !_db.Leads.Any(l => l.Id == f.LeadId && l.Status == LeadStatus.Interested))
                );
            }
            else if (cat is "hot" or "interested")
            {
                // Hot Leads Follow Up: exclusively leads marked with Hot Lead status
                q = q.Where(f =>
                    !(_db.Leads.Any(l => l.Id == f.LeadId && (l.Status == LeadStatus.NoAnswer || l.NoAnswerAttempts > 0)))
                    && !f.Title.StartsWith("Retry:")
                    && (_db.Leads.Any(l => l.Id == f.LeadId && l.Status == LeadStatus.Interested) || f.Title.StartsWith("Hot Leads"))
                );
            }
            else if (cat == "normal")
            {
                if (ProjectConfig.IsMidFit(config["ProjectName"]))
                {
                    // In Medfits, "Interested" shows the Interested leads view; scheduled follow-ups for Interested leads stay in Follow-ups.
                    q = q.Where(f =>
                        !(_db.Leads.Any(l => l.Id == f.LeadId && (l.Status == LeadStatus.NoAnswer || l.NoAnswerAttempts > 0) && l.Status != LeadStatus.Interested))
                        && !f.Title.StartsWith("Retry:")
                    );
                }
                else
                {
                    // Normal Follow Ups: filter out and exclude all No Answer and Hot Leads records. Only standard follow-ups remain.
                    q = q.Where(f =>
                        !(_db.Leads.Any(l => l.Id == f.LeadId && (l.Status == LeadStatus.NoAnswer || l.NoAnswerAttempts > 0 || l.Status == LeadStatus.Interested)))
                        && !f.Title.StartsWith("Retry:")
                        && !f.Title.StartsWith("Hot Leads")
                    );
                }
            }
            // If cat == "all", no category filter is applied.
        }

        var today = FollowUpService.TodayStartUtc();
        var tomorrow = today.AddDays(1);
        var dayAfter = today.AddDays(2);
        var recentDone = FollowUpService.Clock().AddDays(-30);
        var counts = new FollowUpCounts
        {
            Overdue = await q.CountAsync(f => f.Status == FollowUpStatus.Pending && f.DueAt < today),
            Today = await q.CountAsync(f => f.Status == FollowUpStatus.Pending && f.DueAt >= today && f.DueAt < tomorrow),
            Tomorrow = await q.CountAsync(f => f.Status == FollowUpStatus.Pending && f.DueAt >= tomorrow && f.DueAt < dayAfter),
            Later = await q.CountAsync(f => f.Status == FollowUpStatus.Pending && f.DueAt >= dayAfter),
            Upcoming = await q.CountAsync(f => f.Status == FollowUpStatus.Pending && f.DueAt >= tomorrow),
            Done = await q.CountAsync(f => f.Status != FollowUpStatus.Pending && f.CompletedAt >= recentDone),
            Messages = await q.CountAsync(f => f.Status == FollowUpStatus.Pending && f.DueAt < tomorrow && f.SuggestedMessage != null && f.SuggestedMessage != ""),
            Sent = await q.CountAsync(f => f.Status == FollowUpStatus.Done && f.CompletedAt >= recentDone && f.Outcome != null && f.Outcome.StartsWith("Sent")),
        };

        var filtered = scope switch
        {
            "overdue" => q.Where(f => f.Status == FollowUpStatus.Pending && f.DueAt < today).OrderBy(f => f.DueAt),
            "today" => q.Where(f => f.Status == FollowUpStatus.Pending && f.DueAt >= today && f.DueAt < tomorrow).OrderBy(f => f.DueAt),
            "tomorrow" => q.Where(f => f.Status == FollowUpStatus.Pending && f.DueAt >= tomorrow && f.DueAt < dayAfter).OrderBy(f => f.DueAt),
            "later" => q.Where(f => f.Status == FollowUpStatus.Pending && f.DueAt >= dayAfter).OrderBy(f => f.DueAt),
            "upcoming" => q.Where(f => f.Status == FollowUpStatus.Pending && f.DueAt >= tomorrow).OrderBy(f => f.DueAt),
            "done" => q.Where(f => f.Status != FollowUpStatus.Pending && f.CompletedAt >= recentDone).OrderByDescending(f => f.CompletedAt),
            "messages" => q.Where(f => f.Status == FollowUpStatus.Pending && f.DueAt < tomorrow && f.SuggestedMessage != null && f.SuggestedMessage != "").OrderBy(f => f.DueAt),
            "sent" => q.Where(f => f.Status == FollowUpStatus.Done && f.CompletedAt >= recentDone && f.Outcome != null && f.Outcome.StartsWith("Sent")).OrderByDescending(f => f.CompletedAt),
            _ => q.Where(f => f.Status == FollowUpStatus.Pending).OrderBy(f => f.DueAt),
        };
        var rows = await filtered.Take(Math.Clamp(take, 1, 500)).ToListAsync();
        return new FollowUpListResponse { Success = true, Counts = counts, Items = await MapAsync(rows) };
    }

    private async Task<List<FollowUpDto>> MapAsync(List<FollowUp> rows)
    {
        var leadIds = rows.Select(r => r.LeadId).Distinct().ToList();
        var leadMap = await _db.Leads.AsNoTracking().Where(l => leadIds.Contains(l.Id)).ToDictionaryAsync(l => l.Id, l => new { l.Name, l.Phone, l.Notes, l.AssessmentNotes, l.Priority });
        var owners = await _db.Employees.AsNoTracking().ToDictionaryAsync(e => e.Id, e => e.Name);
        return rows.Select(r =>
        {
            leadMap.TryGetValue(r.LeadId, out var l);
            var leadNotes = !string.IsNullOrWhiteSpace(l?.Notes) ? l.Notes : l?.AssessmentNotes;
            var prio = l?.Priority.ToCode() ?? LeadPriorities.Normal;
            return r.ToDto(l?.Name ?? "Unknown lead", l?.Phone ?? "", r.AssignedToEmployeeId is { } id ? owners.GetValueOrDefault(id) : null, owners, leadNotes, prio);
        }).ToList();
    }

    /// <summary>The follow-up if the caller may touch it: any for admins, their own or on their leads for sales (404 otherwise).</summary>
    private async Task<FollowUp?> FindAsync(long id)
    {
        var f = await _db.FollowUps.FirstOrDefaultAsync(x => x.Id == id);
        if (f is null) return null;
        if (CanAll("followups") || CanAll("leads") || CanAll("care") || CanAll("interested")) return f;
        if (MyId is null) return f;
        if (f.AssignedToEmployeeId == MyId) return f;

        // An employee can also touch any follow-up on a lead assigned to them or unassigned
        var lead = await _db.Leads.AsNoTracking().FirstOrDefaultAsync(l => l.Id == f.LeadId);
        if (lead != null && (lead.AssignedToEmployeeId == MyId || (f.AssignedToEmployeeId == null && lead.AssignedToEmployeeId == null)))
            return f;

        return null;
    }

    private static NotFoundObjectResult NoItem() => new(new ApiResult { Success = false, Message = "Follow-up not found" });

    [HttpPost("followups")]
    public async Task<IActionResult> Create(FollowUpCreateRequest r)
    {
        var (item, error) = await followUps.CreateManualAsync(r, MyActorId, CanAll("followups"), MyId);
        if (item is null) return BadRequest(new ApiResult { Success = false, Message = error });
        return StatusCode(201, new ApiResult { Success = true, Message = $"Follow-up scheduled for {FollowUpService.FormatDue(item.DueAt)}" });
    }

    [HttpPut("followups/{id:long}/complete")]
    public async Task<IActionResult> Complete(long id, FollowUpCompleteRequest r)
    {
        var item = await FindAsync(id);
        if (item is null) return NoItem();
        if (item.AssignedToEmployeeId == null && MyId is not null) item.AssignedToEmployeeId = MyId;
        var (ok, message) = await followUps.CompleteAsync(item, r, MyActorId, MyId);
        return ok ? Ok(new ApiResult { Success = true, Message = message }) : BadRequest(new ApiResult { Success = false, Message = message });
    }

    [HttpPut("followups/{id:long}/reschedule")]
    public async Task<IActionResult> Reschedule(long id, FollowUpRescheduleRequest r)
    {
        var item = await FindAsync(id);
        if (item is null) return NoItem();
        if (item.Status != FollowUpStatus.Pending) return BadRequest(new ApiResult { Success = false, Message = "This follow-up is already closed." });
        var due = r.DueAt.Kind == DateTimeKind.Local ? r.DueAt.ToUniversalTime() : DateTime.SpecifyKind(r.DueAt, DateTimeKind.Utc);
        if (due < FollowUpService.Clock().AddMinutes(-5)) return BadRequest(new ApiResult { Success = false, Message = "Choose a time in the future." });
        if (CanAll("followups") && r.AssignedToEmployeeId is { } emp && !await _db.Employees.AnyAsync(e => e.Id == emp && e.IsActive))
            return BadRequest(new ApiResult { Success = false, Message = "That employee is not active." });
        var targetOwner = CanAll("followups") && r.AssignedToEmployeeId is not null ? r.AssignedToEmployeeId : item.AssignedToEmployeeId ?? MyId;
        await followUps.RescheduleAsync(item, due, targetOwner, changeOwner: true);

        // Record reschedule in lead history so it is captured in employee daily production
        _db.LeadStatusHistory.Add(new LeadStatusHistory
        {
            LeadId = item.LeadId,
            FromStatus = LeadStatus.FollowUp,
            ToStatus = LeadStatus.FollowUp,
            Note = $"Follow-up rescheduled to {FollowUpService.FormatDue(due)}",
            ChangedBy = MyActorId,
            CreatedAt = FollowUpService.Clock()
        });
        await _db.SaveChangesAsync();

        return Ok(new ApiResult { Success = true, Message = $"Rescheduled to {FollowUpService.FormatDue(due)}" });
    }

    /// <summary>Close a task without doing it (e.g. the customer already ordered).</summary>
    [HttpPut("followups/{id:long}/skip")]
    public async Task<IActionResult> Skip(long id)
    {
        var item = await FindAsync(id);
        if (item is null) return NoItem();
        if (item.Status != FollowUpStatus.Pending) return BadRequest(new ApiResult { Success = false, Message = "This follow-up is already closed." });
        if (item.AssignedToEmployeeId == null && MyId is not null) item.AssignedToEmployeeId = MyId;
        item.Status = FollowUpStatus.Skipped; item.CompletedAt = FollowUpService.Clock(); item.CompletedBy = MyActorId; item.Outcome = "skipped";
        await _db.SaveChangesAsync();
        return Ok(new ApiResult { Success = true, Message = "Follow-up skipped" });
    }

    [HttpPost("followups/{id:long}/send")]
    public async Task<IActionResult> Send(long id)
    {
        var item = await FindAsync(id);
        if (item is null) return NoItem();
        var (ok, message) = await followUps.SendNowAsync(item, MyName, MyActorId);
        return ok ? Ok(new ApiResult { Success = true, Message = message }) : BadRequest(new ApiResult { Success = false, Message = message });
    }

    /// <summary>Sends every WhatsApp message that is due today or earlier (the caller's own, or everyone's with full access). Stops when the monthly limit is reached.</summary>
    [HttpPost("followups/send-due")]
    public async Task<IActionResult> SendDue()
    {
        var tomorrow = FollowUpService.TodayStartUtc().AddDays(1);
        var q = _db.FollowUps.Where(f => f.Status == FollowUpStatus.Pending && f.DueAt < tomorrow);
        if (!CanAll("followups")) q = q.Where(f => f.AssignedToEmployeeId == MyId);
        var (sent, failed, skipped, message) = await followUps.SendDueAsync(q, MyName, completedBy: MyActorId);
        return Ok(new ApiResult { Success = sent > 0 || (failed == 0 && skipped == 0), Message = message });
    }

    /// <summary>Usage of the monthly WhatsApp allowance, shown above the follow-up list so staff know before sending.</summary>
    [HttpGet("followups/whatsapp-usage")]
    public Task<WhatsAppLimitDto> WhatsAppUsage() => whatsapp.GetLimitStatusAsync();

    // ---- Settings & journey plan ----------------------------------------------------------

    [HttpGet("followups/settings")]
    public async Task<FollowUpSettingsDto> GetSettings() => await followUps.GetSettingsAsync();

    [HttpPut("followups/settings")]
    public async Task<IActionResult> SaveSettings(FollowUpSettingsRequest r)
    {
        await followUps.SaveSettingsAsync(r);
        return Ok(new ApiResult { Success = true, Message = "Settings saved" });
    }

    // ---- Reports ---------------------------------------------------------------------------

    private static DateTime? ParseDate(string? s) =>
        DateTime.TryParseExact(s, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var d) ? d.Date : null;

    [HttpGet("crm/dashboard")]
    public async Task<CrmDashboardResponse> CrmDashboard([FromServices] CrmDashboardService crm, [FromQuery] int days = 30, [FromQuery] string? from = null, [FromQuery] string? to = null) =>
        await crm.BuildAsync(days, CanAll("crm") ? null : MyId, ParseDate(from), ParseDate(to));

    [HttpGet("followups/report")]
    public async Task<FollowUpReportResponse> Report([FromQuery] int days = 30, [FromQuery] string? from = null, [FromQuery] string? to = null) =>
        await followUps.ReportAsync(days, CanAll("followups") ? null : MyId, ParseDate(from), ParseDate(to));

    // ---- Notifications ----------------------------------------------------------------------

    private IQueryable<Notification> MyNotifications() =>
        _db.Notifications.Where(n => n.EmployeeId == MyId || ((IsAdmin || CanAll("followups")) && n.EmployeeId == null));

    [HttpGet("notifications")]
    public async Task<NotificationListResponse> Notifications([FromServices] StaffAvailability presence, [FromQuery] string? category = null)
    {
        if (MyId is { } me) await presence.CheckInAsync(me); // the bell polls every 30 s, which doubles as the online signal
        var q = MyNotifications().AsNoTracking();

        var unreadKinds = await q.Where(n => n.ReadAt == null).Select(n => n.Kind).ToListAsync();
        var categoryCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            [NotificationCategories.All] = unreadKinds.Count,
            [NotificationCategories.FollowUps] = unreadKinds.Count(k => NotificationCategories.FromKind(k) == NotificationCategories.FollowUps),
            [NotificationCategories.Leads] = unreadKinds.Count(k => NotificationCategories.FromKind(k) == NotificationCategories.Leads),
            [NotificationCategories.Orders] = unreadKinds.Count(k => NotificationCategories.FromKind(k) == NotificationCategories.Orders),
            [NotificationCategories.Tasks] = unreadKinds.Count(k => NotificationCategories.FromKind(k) == NotificationCategories.Tasks),
        };

        var query = q;
        if (!string.IsNullOrEmpty(category) && !string.Equals(category, NotificationCategories.All, StringComparison.OrdinalIgnoreCase))
        {
            var cat = category.Trim().ToLowerInvariant();
            query = cat switch
            {
                NotificationCategories.FollowUps or "followup" => query.Where(n => n.Kind.ToLower() == "overdue" || n.Kind.ToLower() == "due" || n.Kind.ToLower() == "reminder"),
                NotificationCategories.Leads or "lead" => query.Where(n => n.Kind.ToLower() == "lead" || n.Kind.ToLower() == "transfer"),
                NotificationCategories.Orders or "order" => query.Where(n => n.Kind.ToLower() == "order"),
                NotificationCategories.Tasks or "task" => query.Where(n => n.Kind.ToLower() != "overdue" && n.Kind.ToLower() != "due" && n.Kind.ToLower() != "reminder" && n.Kind.ToLower() != "lead" && n.Kind.ToLower() != "transfer" && n.Kind.ToLower() != "order"),
                _ => query
            };
        }

        var isAll = string.IsNullOrEmpty(category) || string.Equals(category, NotificationCategories.All, StringComparison.OrdinalIgnoreCase);
        var items = await query.OrderBy(n => n.ReadAt == null ? 0 : 1)
                               .ThenByDescending(n => n.CreatedAt)
                               .Take(isAll ? 100 : 50)
                               .ToListAsync();
        return new NotificationListResponse
        {
            Success = true,
            Unread = unreadKinds.Count,
            CategoryCounts = categoryCounts,
            Items = items.Select(n => new NotificationDto
            {
                Id = n.Id,
                Kind = n.Kind,
                Category = NotificationCategories.FromKind(n.Kind),
                Title = n.Title,
                Body = n.Body,
                Link = n.Link,
                CreatedAt = n.CreatedAt,
                IsRead = n.ReadAt != null
            }).ToList(),
        };
    }

    /// <summary>Called on sign-out so the person stops receiving auto-assigned work at once.</summary>
    [HttpPost("presence/offline")]
    public async Task<IActionResult> GoOffline([FromServices] StaffAvailability presence, [FromServices] LeadService leads)
    {
        if (MyId is { } me) { await presence.CheckOutAsync(me); await leads.SwitchOffWhatsAppAsync(me, "Owner signed out", "auto"); }
        return Ok(new ApiResult { Success = true });
    }

    /// <summary>Staff switch for receiving auto-assigned WhatsApp leads.</summary>
    [HttpGet("presence/whatsapp")]
    public async Task<WhatsAppActiveResponse> GetWhatsAppActive([FromServices] StaffAvailability presence) =>
        new() { Success = true, Active = MyId is { } me && await presence.IsWhatsAppActiveAsync(me) };

    [HttpPut("presence/whatsapp")]
    public async Task<WhatsAppActiveResponse> SetWhatsAppActive([FromBody] WhatsAppActiveRequest req, [FromServices] StaffAvailability presence, [FromServices] LeadService leads)
    {
        if (MyId is not { } me) return new() { Success = false, Message = "Only team members with their own login can switch this." };
        var given = 0;
        if (req.Active)
        {
            await presence.SetWhatsAppActiveAsync(me, true);
            await presence.CheckInAsync(me); // switching on counts as being here right now
            given = await leads.AssignWaitingAsync() + await leads.RebalanceAsync(); // right away: waiting leads, then unopened leads shared out evenly with everyone already online
        }
        else await leads.SwitchOffWhatsAppAsync(me, "Owner switched WhatsApp off", MyActorId); // their not-yet-started leads move to someone active
        return new() { Success = true, Active = req.Active, Message = req.Active ? (given > 0 ? $"You are WhatsApp active. {given} lead(s) were shared out." : "You are WhatsApp active. New WhatsApp leads can now come to you.") : "WhatsApp off. You will not get new WhatsApp leads." };
    }

    [HttpPut("notifications/read-all")]
    public async Task<IActionResult> ReadAll([FromQuery] string? category = null)
    {
        var now = FollowUpService.Clock();
        var q = MyNotifications().Where(n => n.ReadAt == null);
        if (!string.IsNullOrEmpty(category) && !string.Equals(category, NotificationCategories.All, StringComparison.OrdinalIgnoreCase))
        {
            q = category.ToLowerInvariant() switch
            {
                NotificationCategories.FollowUps or "followup" => q.Where(n => n.Kind.ToLower() == "overdue" || n.Kind.ToLower() == "due" || n.Kind.ToLower() == "reminder"),
                NotificationCategories.Leads or "lead" => q.Where(n => n.Kind.ToLower() == "lead" || n.Kind.ToLower() == "transfer"),
                NotificationCategories.Orders or "order" => q.Where(n => n.Kind.ToLower() == "order"),
                NotificationCategories.Tasks or "task" => q.Where(n => n.Kind.ToLower() != "overdue" && n.Kind.ToLower() != "due" && n.Kind.ToLower() != "reminder" && n.Kind.ToLower() != "lead" && n.Kind.ToLower() != "transfer" && n.Kind.ToLower() != "order"),
                _ => q
            };
        }
        foreach (var n in await q.ToListAsync()) n.ReadAt = now;
        await _db.SaveChangesAsync();
        return Ok(new ApiResult { Success = true });
    }

    [HttpPut("notifications/{id:long}/read")]
    public async Task<IActionResult> Read(long id)
    {
        var n = await MyNotifications().FirstOrDefaultAsync(x => x.Id == id);
        if (n is not null && n.ReadAt is null) { n.ReadAt = FollowUpService.Clock(); await _db.SaveChangesAsync(); }
        return Ok(new ApiResult { Success = true });
    }
}
