namespace Nuraherbex.Api.Options;

public class StoreOptions
{
    public const string Section = "Store";
    public string FrontendUrl { get; set; } = "https://nura.apmiot.com";
    public string ApiPublicUrl { get; set; } = "https://nuraapi.apmiot.com";
    public string SupportEmail { get; set; } = "care@nuraherbex.com";
    public string SupportPhone { get; set; } = "9047479047";
    public decimal FreeShippingThreshold { get; set; } = 999;
    public decimal FlatShippingFee { get; set; } = 99;

    // Seller details printed on tax invoices. Set these in appsettings (Store section) before issuing real invoices.
    public string SellerLegalName { get; set; } = "Nura Herbex";
    public string SellerAddress { get; set; } = "";
    public string SellerGstin { get; set; } = "";
    /// <summary>Seller's state (e.g. "Maharashtra"). Same state as the buyer: GST split into CGST + SGST; otherwise IGST. Empty: a single GST line.</summary>
    public string SellerState { get; set; } = "";
    /// <summary>GST rate in percent; listed prices are GST-inclusive.</summary>
    public decimal GstRatePercent { get; set; } = 18;
}

public class JwtOptions
{
    public const string Section = "Jwt";
    public string Issuer { get; set; } = "nuraherbex-api";
    public string Audience { get; set; } = "nuraherbex-clients";
    /// <summary>HMAC signing key, minimum 32 characters. Set via user-secrets / environment.</summary>
    public string Secret { get; set; } = "";
    public int CustomerTokenDays { get; set; } = 30;
    public int AdminTokenHours { get; set; } = 8;
}

public class AdminOptions
{
    public const string Section = "Admin";
    public string PasswordHash { get; set; } = "";
    public string Email { get; set; } = "";
    public string Password { get; set; } = "";
}

public class PayUOptions
{
    public const string Section = "PayU";
    public string MerchantKey { get; set; } = "";
    public string MerchantSalt { get; set; } = "";
    /// <summary>test | live</summary>
    public string Env { get; set; } = "test";
    /// <summary>Demo only: when no key/salt is set, auto-approve payments without PayU. Never enable in production.</summary>
    public bool AllowSimulation { get; set; }
    public bool IsConfigured => !string.IsNullOrWhiteSpace(MerchantKey) && !string.IsNullOrWhiteSpace(MerchantSalt);
    public string ActionUrl => Env == "live" ? "https://secure.payu.in/_payment" : "https://test.payu.in/_payment";
}

public class ShiprocketOptions
{
    public const string Section = "Shiprocket";
    public string ApiUrl { get; set; } = "https://apiv2.shiprocket.in/v1/external";
    public string Email { get; set; } = "";
    public string Password { get; set; } = "";
    public string Token { get; set; } = "";
    public string PickupLocation { get; set; } = "Primary";
    public string WebhookToken { get; set; } = "";
    public bool IsConfigured => !string.IsNullOrWhiteSpace(Token) || (!string.IsNullOrWhiteSpace(Email) && !string.IsNullOrWhiteSpace(Password));
}

public class ShippingOptions
{
    public const string Section = "Shipping";
    /// <summary>Legacy configuration only. New confirmed orders are booked through Shadowfax; existing bookings retain their recorded courier.</summary>
    public string Provider { get; set; } = "Shadowfax";
}

public class ShadowfaxAddress
{
    public string Name { get; set; } = "";
    public string Contact { get; set; } = "";
    public string AddressLine1 { get; set; } = "";
    public string AddressLine2 { get; set; } = "";
    public string City { get; set; } = "";
    public string State { get; set; } = "";
    public string Pincode { get; set; } = "";
    public string Email { get; set; } = "";
    /// <summary>Seller pickup code registered with Shadowfax; required for marketplace orders.</summary>
    public string UniqueCode { get; set; } = "";
    public bool IsComplete => !string.IsNullOrWhiteSpace(AddressLine1)
        && !string.IsNullOrWhiteSpace(City) && !string.IsNullOrWhiteSpace(Pincode)
        && Pincode.Length == 6 && Pincode.All(char.IsDigit);
}

public class ShadowfaxOptions
{
    public const string Section = "Shadowfax";
    /// <summary>staging | production</summary>
    public string Env { get; set; } = "staging";
    public string Token { get; set; } = "";
    public string StagingToken { get; set; } = "";
    /// <summary>marketplace (Shadowfax picks up from the seller) | warehouse (you hand over at a Shadowfax facility).</summary>
    public string OrderType { get; set; } = "marketplace";
    /// <summary>Regular or Surface, as provisioned for this Shadowfax account.</summary>
    public string ServiceTier { get; set; } = "Regular";
    /// <summary>Value Shadowfax sends in the callback Authorization header (set in the Shadowfax client portal, Webhook tab).</summary>
    public string WebhookToken { get; set; } = "";
    /// <summary>Book the Shadowfax pickup automatically once an order is confirmed (COD placed / online payment verified), using the catalog parcel estimate. Set false to require the admin Packed + Book steps.</summary>
    public bool AutoBook { get; set; } = true;
    public ShadowfaxAddress Pickup { get; set; } = new();
    /// <summary>Return-to-seller / return-to-origin address. Falls back to <see cref="Pickup"/> when empty.</summary>
    public ShadowfaxAddress Return { get; set; } = new();
    public bool IsProduction => Env.Equals("production", StringComparison.OrdinalIgnoreCase);
    public string ApiUrl => IsProduction ? "https://dale.shadowfax.in/api" : "https://dale.staging.shadowfax.in/api";
    public string ActiveToken => IsProduction ? Token : StagingToken;
    public bool IsConfigured => !string.IsNullOrWhiteSpace(ActiveToken);
}

public class EmailOptions
{
    public const string Section = "Email";
    public string ResendApiKey { get; set; } = "";
    public string From { get; set; } = "Nura Herbex <care@nuraherbex.com>";
    public SmtpSettings Smtp { get; set; } = new();

    /// <summary>SMTP is used when Email:Smtp:Host is set; otherwise the Resend HTTP API.</summary>
    public bool IsConfigured => Smtp.IsConfigured || !string.IsNullOrWhiteSpace(ResendApiKey);
}

/// <summary>Direct SMTP submission — Gmail app password, Google Workspace, or any mail server.</summary>
public class SmtpSettings
{
    public string Host { get; set; } = "";
    public int Port { get; set; } = 587;
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
    public bool EnableSsl { get; set; } = true;

    /// <summary>Host alone is enough: a trusted relay may not need credentials.</summary>
    public bool IsConfigured => !string.IsNullOrWhiteSpace(Host) && Port > 0;
}

public class WhatsAppOptions
{
    public const string Section = "WhatsApp";
    /// <summary>The string you type into "Verify token" in Meta's webhook configuration.</summary>
    public string VerifyToken { get; set; } = "";
    /// <summary>Alias for VerifyToken to match Meta webhook naming conventions.</summary>
    public string WebhookVerifyToken { get => VerifyToken; set { if (!string.IsNullOrWhiteSpace(value)) VerifyToken = value; } }
    /// <summary>Meta App Secret — used to validate X-Hub-Signature-256 on incoming events.</summary>
    public string AppSecret { get; set; } = "";
    /// <summary>Permanent system-user access token for the Cloud API (outbound messages).</summary>
    public string AccessToken { get; set; } = "";
    public string PhoneNumberId { get; set; } = "";
    public string ApiVersion { get; set; } = "v21.0";
    public string DefaultCountryCode { get; set; } = "91";
    /// <summary>Folder for photos, stickers and voice notes customers send. Empty = App_Data/whatsapp-media next to the API. Keep it outside the deployment folder so redeploys do not delete it.</summary>
    public string MediaPath { get; set; } = "";
    /// <summary>Folder for the file library (PDFs and videos staff send). Empty = App_Data/whatsapp-library next to the API. Keep it outside the deployment folder so redeploys do not delete it.</summary>
    public string LibraryPath { get; set; } = "";
    /// <summary>Approved template names. Leave empty to send plain text (only deliverable inside the 24h customer-service window).</summary>
    public string OrderConfirmationTemplate { get; set; } = "";
    public string OrderShippedTemplate { get; set; } = "";
    public string OrderDeliveredTemplate { get; set; } = "";
    /// <summary>Approved template for the one-time customer welcome. Body variables: {{1}} first name, {{2}} order id, {{3}} care person. Used when the 24-hour window is closed.</summary>
    public string CustomerWelcomeTemplate { get; set; } = "";
    public string TemplateLanguage { get; set; } = "en";
    public bool AutoReplyEnabled { get; set; } = true;
    public bool CanSend => !string.IsNullOrWhiteSpace(AccessToken) && !string.IsNullOrWhiteSpace(PhoneNumberId);
}

public class GoogleDriveOptions
{
    public const string Section = "GoogleDrive";
    public string ServiceAccountEmail { get; set; } = "";
    public string PrivateKeyPem { get; set; } = "";
    public string RootFolderId { get; set; } = "";
    public bool MakePublicOnShare { get; set; } = true;
    public bool IsConfigured => !string.IsNullOrWhiteSpace(ServiceAccountEmail) && !string.IsNullOrWhiteSpace(PrivateKeyPem);
}
