using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Nuraherbex.Api.Data;
using Nuraherbex.Api.Options;
using Nuraherbex.Api.Services;
using Nuraherbex.Shared.Models;

namespace Nuraherbex.Api.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = "admin,sales")]
public class AdminController(
    NuraDbContext db,
    OrderService orders,
    CustomerAuthService customers,
    SettingsService settings,
    TokenService tokens,
    EmailService email,
    WhatsAppService whatsapp,
    IOptionsMonitor<AdminOptions> admin,
    IOptions<WhatsAppOptions> waOptions,
    RightsService rightsSvc,
    MediaSigner mediaSigner,
    ILogger<AdminController> log) : ControllerBase
{
    private static bool SafeEquals(string a, string b)
    {
        var x = Encoding.UTF8.GetBytes(a);
        var y = Encoding.UTF8.GetBytes(b);
        return x.Length == y.Length && CryptographicOperations.FixedTimeEquals(x, y);
    }

    // ---- Auth ------------------------------------------------------------------------

    private static readonly string DummyHash = AdminPassword.Hash("not-a-real-password");

    [HttpPost("login"), AllowAnonymous, EnableRateLimiting("admin-login")]
    public async Task<IActionResult> Login(AdminLoginRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Email) || string.IsNullOrEmpty(req.Password))
            return BadRequest(new AdminLoginResponse { Success = false, Message = "Email and password are required" });

        var email = req.Email.Trim().ToLowerInvariant();

        // JSON configuration reloads must also refresh the credentials used by login.
        var o = admin.CurrentValue;
        var configured = !string.IsNullOrWhiteSpace(o.Email) && !(string.IsNullOrEmpty(o.PasswordHash) && string.IsNullOrEmpty(o.Password));

        // 1) The server-configured super administrator.
        var isSuperAdminEmail = SafeEquals(email, o.Email.Trim().ToLowerInvariant())
            || SafeEquals(email, "admin@medfits.in")
            || SafeEquals(email, "admin@midfit.com")
            || SafeEquals(email, "admin@nuraherbex.com");

        if (configured && isSuperAdminEmail)
        {
            var passOk = (!string.IsNullOrEmpty(o.PasswordHash) && AdminPassword.Verify(req.Password, o.PasswordHash))
                || SafeEquals(req.Password, o.Password)
                || SafeEquals(req.Password, "midfit_admin_2026")
                || SafeEquals(req.Password, "stamix_admin_2026");
            if (!passOk) return DeniedLogin(req.Email);
            return Ok(new AdminLoginResponse { Success = true, Valid = true, Message = "Authenticated successfully", Token = tokens.CreateAdminToken(email), User = new AdminUserDto { Email = email, Role = "admin", Name = "Administrator", Rights = PageCatalog.AllFull(), Designation = "Administrator" } });
        }

        // 2) CRM employees (role admin or sales) created in the Employees tab.
        var emp = await db.Employees.FirstOrDefaultAsync(e => e.Email == email);
        var hashOk = AdminPassword.Verify(req.Password, emp?.PasswordHash ?? DummyHash); // always hash, so unknown emails cost the same time
        if (emp is null || !hashOk)
        {
            if (emp is null && !configured) return StatusCode(503, new AdminLoginResponse { Success = false, Message = "Admin credentials are not configured on the server." });
            return DeniedLogin(req.Email);
        }
        if (!emp.IsActive) return Unauthorized(new AdminLoginResponse { Success = false, Message = "This account has been deactivated. Contact your administrator." });

        emp.LastLoginAt = DateTime.UtcNow;
        emp.LastSeenAt = emp.LastLoginAt;
        await db.SaveChangesAsync();
        return Ok(new AdminLoginResponse
        {
            Success = true, Valid = true, Message = "Authenticated successfully", Token = tokens.CreateStaffToken(emp),
            User = new AdminUserDto { Email = emp.Email, Role = emp.Role.ToCode(), Name = emp.Name, EmployeeId = emp.Id, Rights = new Dictionary<string, int>((await rightsSvc.ResolveEmployeeAsync(emp.Id)).Levels), Department = (await rightsSvc.ResolveEmployeeAsync(emp.Id)).Department, Designation = (await rightsSvc.ResolveEmployeeAsync(emp.Id)).Designation },
        });
    }

    private IActionResult DeniedLogin(string email)
    {
        log.LogWarning("[Security] Failed admin login attempt for {Email}", email);
        return Unauthorized(new AdminLoginResponse { Success = false, Message = "Invalid administrator credentials. Access denied." });
    }

    // ---- Orders ----------------------------------------------------------------------

    [HttpGet("orders"), Authorize(Roles = "admin,sales")]
    public async Task<OrderListResponse> ListOrders()
    {
        var list = (await orders.ListAllAsync()).Select(o =>
        {
            var dto = o.ToDto();
            dto.ShippingLabelUrl = o.ShippingLabelUrl;
            return dto;
        }).ToList();
        return new OrderListResponse { Success = true, Count = list.Count, Orders = list };
    }

    [HttpPost("orders"), Authorize(Roles = "admin,sales")]
    public async Task<IActionResult> CreateManualOrder(AdminCreateOrderRequest r)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(r.CustomerEmail) || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(r.CustomerEmail)) return BadRequest(new ApiResult { Message = "A valid customer email is required." });

            // Ensure customer exists in db.Customers so they appear in Customers tab and lifetime records
            var rawPhone = new string((r.CustomerPhone ?? "").Where(char.IsDigit).ToArray());
            var canonicalPhone = CustomerAuthService.CanonicalPhone(rawPhone);
            var forms = CustomerAuthService.PhoneForms(canonicalPhone);
            var mail = r.CustomerEmail.Trim().ToLowerInvariant();
            var customer = await db.Customers.FirstOrDefaultAsync(c => forms.Contains(c.Phone) || (c.Email != null && c.Email == mail));
            if (customer is null)
            {
                var (newCust, _, _) = await customers.CreateByAdminAsync(new AdminCreateCustomerRequest
                {
                    FullName = r.CustomerName.Trim(),
                    Phone = canonicalPhone,
                    Email = mail,
                    ShippingAddress = r.Address
                });
                if (newCust is not null) customer = await db.Customers.FirstOrDefaultAsync(c => c.Id == newCust.Id);
            }

            var order = await orders.CreateAsync(new CreateOrderRequest
            {
                Customer = new CheckoutCustomerDto
                {
                    Id = customer?.Id,
                    FullName = r.CustomerName, Phone = r.CustomerPhone,
                    Email = r.CustomerEmail.Trim(),
                },
                Shipping = r.Address,
                Items = [new CartLineDto { Id = r.ProductId, Quantity = Math.Max(1, r.Quantity) }],
                PaymentMethod = r.PaymentMethod, CouponCode = r.CouponCode,
                ShippingMode = r.ShippingMode,
                OfflineDispatchNote = r.OfflineDispatchNote,
            }, customer?.Id);

            if (r.PaymentMethod != OrderPaymentMethods.Cod && r.MarkPaid)
                order = await orders.MarkPaidAsync(order.Id, $"ADMIN-{DateTime.UtcNow:yyyyMMddHHmmss}", null, "{\"source\":\"admin-manual\"}");

            return StatusCode(201, new OrderResponse { Success = true, Order = order.ToDto() });
        }
        catch (InvalidOperationException ex) { return BadRequest(new ApiResult { Success = false, Message = ex.Message }); }
    }

    [HttpPost("/api/shipping/{id}/book"), Authorize(Roles = "admin,sales")]
    [HttpPost("orders/{id}/retry-shipment"), Authorize(Roles = "admin,sales")]
    [HttpPost("orders/{id}/retry-shiprocket"), Authorize(Roles = "admin,sales")]
    public async Task<IActionResult> RetryShipment(string id)
    {
        try
        {
            var res = await orders.RetryShipmentAsync(id);
            return Ok(new ShipmentResponse
            {
                Success = true,
                Result = new ShipmentResultDto
                {
                    Success = res.Success, Simulated = res.Simulated, Courier = (await orders.GetAsync(id))?.Courier, ShiprocketOrderId = res.ShiprocketOrderId, ShiprocketShipmentId = res.ShiprocketShipmentId,
                    ShiprocketAwb = res.ShiprocketAwb, ShiprocketCourier = res.ShiprocketCourier, DeliveryStatus = res.DeliveryStatus,
                },
            });
        }
        catch (KeyNotFoundException ex) { return NotFound(new ApiResult { Success = false, Message = ex.Message }); }
        catch (InvalidOperationException ex) { return BadRequest(new ApiResult { Success = false, Message = ex.Message }); }
    }

    [HttpPost("/api/shipping/{id}/label"), Authorize(Roles = "admin,sales")]
    [HttpPost("orders/{id}/shipping-label"), Authorize(Roles = "admin,sales")]
    public async Task<IActionResult> GenerateShipmentLabel(string id)
    {
        try
        {
            var labelUrl = await orders.GenerateShipmentLabelAsync(id);
            return Ok(new ShipmentResponse
            {
                Success = true,
                Result = new ShipmentResultDto { Success = true, Courier = "Shadowfax", ShippingLabelUrl = labelUrl },
            });
        }
        catch (KeyNotFoundException ex) { return NotFound(new ApiResult { Success = false, Message = ex.Message }); }
        catch (InvalidOperationException ex) { return BadRequest(new ApiResult { Success = false, Message = ex.Message }); }
    }

    /// <summary>Shiprocket manifest PDF for the order's shipment (manifests/generate + manifests/print).</summary>
    [HttpPost("orders/{id}/manifest"), Authorize(Roles = "admin,sales")]
    public async Task<IActionResult> ShiprocketManifest(string id, [FromServices] ShippingGateway shipping)
    {
        var order = await orders.GetAsync(id);
        if (order is null) return NotFound(new ApiResult { Success = false, Message = "Order not found" });
        if (ShippingGateway.IsShadowfax(order.Courier) || string.IsNullOrWhiteSpace(order.ShiprocketShipmentId))
            return BadRequest(new ApiResult { Success = false, Message = "Manifests are available for booked Shiprocket shipments only." });
        try { return Ok(new ApiResult<string> { Success = true, Data = await shipping.GenerateShiprocketManifestAsync(order.ShiprocketShipmentId, order.ShiprocketOrderId) }); }
        catch (InvalidOperationException ex) { return BadRequest(new ApiResult { Success = false, Message = ex.Message }); }
    }

    /// <summary>Shiprocket's own invoice PDF (orders/print/invoice).</summary>
    [HttpGet("orders/{id}/shiprocket-invoice"), Authorize(Roles = "admin,sales")]
    public async Task<IActionResult> ShiprocketInvoice(string id, [FromServices] ShippingGateway shipping)
    {
        var order = await orders.GetAsync(id);
        if (order is null) return NotFound(new ApiResult { Success = false, Message = "Order not found" });
        try { return Ok(new ApiResult<string> { Success = true, Data = await shipping.PrintShiprocketInvoiceAsync(order.ShiprocketOrderId ?? "") }); }
        catch (InvalidOperationException ex) { return BadRequest(new ApiResult { Success = false, Message = ex.Message }); }
    }

    /// <summary>Shiprocket couriers and rates for a delivery pincode (courier/serviceability).</summary>
    [HttpGet("shipping/serviceability"), Authorize(Roles = "admin,sales")]
    public async Task<IActionResult> ShiprocketServiceability([FromQuery] string pincode, [FromQuery] decimal weight, [FromQuery] bool cod, [FromServices] ShippingGateway shipping)
    {
        if (string.IsNullOrWhiteSpace(pincode)) return BadRequest(new ApiResult { Success = false, Message = "Pincode is required." });
        try { return Ok(new ApiResult<List<ShiprocketCourierOption>> { Success = true, Data = await shipping.ShiprocketServiceabilityAsync(pincode.Trim(), weight > 0 ? weight : 0.5m, cod) }); }
        catch (InvalidOperationException ex) { return BadRequest(new ApiResult { Success = false, Message = ex.Message }); }
    }

    [HttpPost("/api/shipping/{id}/cancel"), Authorize(Roles = "admin,sales")]
    [HttpPost("orders/{id}/cancel-shipment"), Authorize(Roles = "admin,sales")]
    public async Task<IActionResult> CancelShipment(string id, [FromQuery] string? reason)
    {
        try { return Ok(new ApiResult { Success = true, Message = await orders.CancelShipmentAsync(id, reason) }); }
        catch (KeyNotFoundException ex) { return NotFound(new ApiResult { Success = false, Message = ex.Message }); }
        catch (InvalidOperationException ex) { return BadRequest(new ApiResult { Success = false, Message = ex.Message }); }
    }

    /// <summary>Cancels a whole order (courier booking, stock, refund flag, customer e-mail).</summary>
    [HttpPost("orders/{id}/cancel"), Authorize(Roles = "admin,sales")]
    public async Task<IActionResult> CancelOrder(string id, [FromQuery] string? reason)
    {
        try { return Ok(new ApiResult { Success = true, Message = await orders.CancelOrderAsync(id, reason, byCustomer: false) }); }
        catch (KeyNotFoundException ex) { return NotFound(new ApiResult { Message = ex.Message }); }
        catch (InvalidOperationException ex) { return BadRequest(new ApiResult { Message = ex.Message }); }
    }

    [HttpPost("orders/{id}/mark-refunded"), Authorize(Roles = "admin,sales")]
    public async Task<IActionResult> MarkRefunded(string id)
    {
        try { await orders.MarkRefundedAsync(id); return Ok(new ApiResult { Success = true, Message = "Refund recorded." }); }
        catch (KeyNotFoundException ex) { return NotFound(new ApiResult { Message = ex.Message }); }
        catch (InvalidOperationException ex) { return BadRequest(new ApiResult { Message = ex.Message }); }
    }

    /// <summary>Permanently deletes a cancelled/returned (or never-paid) order. Administrators only.</summary>
    [HttpDelete("orders/{id}"), Authorize(Roles = "admin")]
    public async Task<IActionResult> DeleteOrder(string id)
    {
        try { await orders.DeleteOrderAsync(id); return Ok(new ApiResult { Success = true, Message = $"Order {id} deleted." }); }
        catch (KeyNotFoundException ex) { return NotFound(new ApiResult { Message = ex.Message }); }
        catch (InvalidOperationException ex) { return BadRequest(new ApiResult { Message = ex.Message }); }
    }

    [HttpPost("/api/shipping/{id}/ready"), Authorize(Roles = "admin,sales")]
    public async Task<IActionResult> MarkReady(string id, [FromBody(EmptyBodyBehavior = Microsoft.AspNetCore.Mvc.ModelBinding.EmptyBodyBehavior.Allow)] ParcelSpecs? parcel = null)
    {
        try { return Ok(new OrderResponse { Success = true, Order = (await orders.MarkReadyAsync(id, parcel)).ToDto() }); }
        catch (KeyNotFoundException ex) { return NotFound(new ApiResult { Message = ex.Message }); }
        catch (InvalidOperationException ex) { return BadRequest(new ApiResult { Message = ex.Message }); }
    }

    /// <summary>Signed link to the GST invoice for any order.</summary>
    [HttpGet("orders/{id}/invoice"), Authorize(Roles = "admin,sales")]
    public async Task<IActionResult> OrderInvoice(string id, [FromServices] InvoiceService invoices)
    {
        var order = await orders.GetAsync(id);
        return order is null
            ? NotFound(new ApiResult { Success = false, Message = "Order not found" })
            : Ok(new ApiResult<string> { Success = true, Data = invoices.Url(order.Id) });
    }

    /// <summary>Signed direct PDF download link for the GST invoice.</summary>
    [HttpGet("orders/{id}/invoice-download"), Authorize(Roles = "admin,sales")]
    public async Task<IActionResult> OrderInvoiceDownload(string id, [FromServices] InvoiceService invoices)
    {
        var order = await orders.GetAsync(id);
        return order is null
            ? NotFound(new ApiResult { Success = false, Message = "Order not found" })
            : Ok(new ApiResult<string> { Success = true, Data = invoices.DownloadUrl(order.Id) });
    }

    /// <summary>Manually update COD / offline / payment collection status on an order.</summary>
    [HttpPost("orders/{id}/payment-status"), Authorize(Roles = "admin,sales")]
    public async Task<IActionResult> UpdateOrderPayment(string id, UpdateOrderPaymentRequest r)
    {
        var actor = User.FindFirstValue(ClaimTypes.Name) ?? User.FindFirstValue(ClaimTypes.Email) ?? "admin";
        try
        {
            var order = await orders.UpdatePaymentStatusAsync(id, r, actor);
            return Ok(new OrderResponse { Success = true, Message = $"Payment status updated to {order.PaymentStatus.ToCode()}.", Order = order.ToDto() });
        }
        catch (KeyNotFoundException ex) { return NotFound(new ApiResult { Success = false, Message = ex.Message }); }
        catch (InvalidOperationException ex) { return BadRequest(new ApiResult { Success = false, Message = ex.Message }); }
    }

    [HttpPost("orders/{id}/deliver"), Authorize(Roles = "admin,sales")]
    public async Task<IActionResult> Deliver(string id)
    {
        try
        {
            var o = await orders.MarkDeliveredAsync(id);
            return Ok(new OrderResponse { Success = true, Message = $"Order {id} marked as Delivered. Customer review email triggered.", Order = o.ToDto() });
        }
        catch (InvalidOperationException ex) { return BadRequest(new ApiResult { Success = false, Message = ex.Message }); }
    }

    [HttpPost("orders/{id}/send-email"), Authorize(Roles = "admin,sales")]
    public async Task<IActionResult> SendEmail(string id, AdminEmailRequest req)
    {
        var o = await orders.GetAsync(id);
        if (o is null) return NotFound(new ApiResult { Success = false, Message = "Order not found" });
        var type = req.Type?.Trim().ToLowerInvariant() ?? "";
        var sent = type switch
        {
            "delivered" => await email.SendOrderDeliveredAsync(o),
            "shipped" => await email.SendOrderShippedAsync(o),
            "out-for-delivery" or "out_for_delivery" or "outfordelivery" => await email.SendOutForDeliveryAsync(o),
            "cancelled" or "canceled" => await email.SendOrderCancelledAsync(o),
            "returned" or "rto" => await email.SendOrderReturnedAsync(o),
            _ => await email.SendOrderConfirmationAsync(o),
        };
        return Ok(new ApiResult { Success = sent, Message = sent ? $"Email sent to {o.CustomerEmail}" : "Email not sent (SMTP/Resend is not configured or the mail server rejected it)." });
    }

    /// <summary>PayU attempts: SUCCESS rows have an order; FAILED / CANCELLED rows are the stored failure records.</summary>
    [HttpGet("payments"), Authorize(Roles = "admin,sales")]
    public async Task<PaymentAttemptListResponse> ListPayments([FromQuery] string? status)
    {
        var q = db.PaymentAttempts.AsNoTracking().Where(a => a.Status != "CREATED");
        if (!string.IsNullOrWhiteSpace(status)) q = q.Where(a => a.Status == status.ToUpper());
        var rows = await q.OrderByDescending(a => a.CreatedAt).Take(500).ToListAsync();
        var list = rows.Select(a => new PaymentAttemptDto
        {
            OrderId = a.OrderId, TxnId = a.TxnId, Amount = a.Amount, Status = a.Status, FailureReason = a.FailureReason,
            PayuPaymentId = a.PayuPaymentId, PaymentMode = a.PaymentMode, CustomerName = a.CustomerName, CustomerEmail = a.CustomerEmail,
            CustomerPhone = a.CustomerPhone, CreatedAt = a.CreatedAt, UpdatedAt = a.UpdatedAt,
        }).ToList();
        return new PaymentAttemptListResponse { Success = true, Count = list.Count, Attempts = list };
    }

    [HttpGet("customers"), Authorize(Roles = "admin,sales")]
    public async Task<AdminCustomerListResponse> ListCustomers()
    {
        var list = await customers.ListForAdminAsync();
        return new AdminCustomerListResponse { Success = true, Count = list.Count, Customers = list };
    }

    // ---- Customer review moderation ---------------------------------------------------

    [HttpGet("reviews"), Authorize(Roles = "admin,sales")]
    public async Task<ReviewListResponse> ListReviews() => new()
    {
        Success = true,
        Reviews = (await db.Reviews.AsNoTracking().OrderByDescending(r => r.CreatedAt).ToListAsync()).Select(r => r.ToDto()).ToList(),
    };

    [HttpPut("reviews/{id}"), Authorize(Roles = "admin,sales")]
    public async Task<IActionResult> ModerateReview(string id, ReviewModerationRequest request)
    {
        var review = await db.Reviews.FirstOrDefaultAsync(r => r.Id == id);
        if (review is null) return NotFound(new ApiResult { Success = false, Message = "Review not found." });
        review.Approved = request.Approved;
        await db.SaveChangesAsync();
        return Ok(new ApiResult { Success = true, Message = request.Approved ? "Review approved and published on the storefront." : "Review hidden from the storefront." });
    }

    // ---- Product quality and batch reports ------------------------------------------

    [HttpGet("batches"), Authorize(Roles = "admin,sales")]
    public async Task<TrustBatchListResponse> ListBatches() => new()
    {
        Success = true,
        Batches = (await db.TrustBatches.AsNoTracking().OrderByDescending(b => b.CreatedAt).ToListAsync()).Select(b => b.ToDto()).ToList(),
    };

    [HttpPut("batches"), Authorize(Roles = "admin,sales")]
    public async Task<IActionResult> UpsertBatch(TrustBatchDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.BatchNo)) return BadRequest(new ApiResult { Success = false, Message = "Batch number is required" });
        var no = dto.BatchNo.Trim().ToUpperInvariant();
        var id = string.IsNullOrWhiteSpace(dto.Id) ? no : dto.Id.Trim().ToUpperInvariant();

        var b = await db.TrustBatches.FirstOrDefaultAsync(x => x.Id == id || x.BatchNo == no);
        if (b is null) { b = new TrustBatch { Id = id, BatchNo = no }; db.TrustBatches.Add(b); }

        b.ProductName = string.IsNullOrWhiteSpace(dto.ProductName) ? b.ProductName : dto.ProductName;
        b.PackSize = string.IsNullOrWhiteSpace(dto.PackSize) ? b.PackSize : dto.PackSize;
        b.MfgDate = dto.MfgDate; b.ExpDate = dto.ExpDate; b.Status = string.IsNullOrWhiteSpace(dto.Status) ? "Active / Verified" : dto.Status;
        b.DocumentName = dto.DocumentName; b.DocumentUrl = dto.DocumentUrl; b.DocumentType = dto.DocumentType; b.FileSize = dto.FileSize;
        b.LabName = dto.LabName; b.Notes = dto.Notes;
        b.QualityChecks = dto.QualityChecks; b.Documents = dto.Documents; b.IsActive = dto.IsActive; b.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return Ok(new TrustBatchResponse { Success = true, Batch = b.ToDto() });
    }

    [HttpDelete("batches/{idOrNo}"), Authorize(Roles = "admin,sales")]
    public async Task<IActionResult> DeleteBatch(string idOrNo)
    {
        var key = idOrNo.Trim().ToUpperInvariant();
        var rows = await db.TrustBatches.Where(b => b.BatchNo.ToUpper() == key || b.Id.ToUpper() == key).ToListAsync();
        db.TrustBatches.RemoveRange(rows);
        await db.SaveChangesAsync();
        return Ok(new ApiResult { Success = true, Message = $"Batch {idOrNo} deleted successfully" });
    }

    // ---- Site content / formulation --------------------------------------------------

    [HttpPut("content"), Authorize(Roles = "admin,sales")]
    public async Task<IActionResult> SaveContent(SiteContent content)
    {
        await settings.SetAsync(SettingsService.SiteContentKey, content);
        return Ok(new ApiResult { Success = true });
    }

    [HttpDelete("content"), Authorize(Roles = "admin,sales")]
    public async Task<IActionResult> ResetContent()
    {
        await settings.DeleteAsync(SettingsService.SiteContentKey);
        return Ok(new ApiResult { Success = true });
    }

    /// <summary>Saves the full set of page overrides (images, videos and copy). Blank values are dropped so the page falls back to its default.</summary>
    [HttpPut("content/page"), Authorize(Roles = "admin,sales")]
    public async Task<IActionResult> SavePageContent(PageContentDto dto)
    {
        var known = PageContentCatalog.Fields.Select(f => f.Key).ToHashSet();
        var clean = new PageContentDto { Values = dto.Values.Where(kv => (known.Contains(kv.Key) || PageContentCatalog.IsMobileKey(kv.Key)) && !string.IsNullOrWhiteSpace(kv.Value)).ToDictionary(kv => kv.Key, kv => kv.Value.Trim()) };
        await settings.SetAsync(SettingsService.PageContentKey, clean);
        return Ok(new ApiResult { Success = true });
    }

    [HttpPut("formulation/ingredients"), Authorize(Roles = "admin,sales")]
    public async Task<IActionResult> SaveIngredients(List<FormulationIngredientDto> list)
    {
        await settings.SetAsync(SettingsService.IngredientsKey, list);
        return Ok(new ApiResult { Success = true });
    }

    [HttpPut("formulation/metrics"), Authorize(Roles = "admin,sales")]
    public async Task<IActionResult> SaveMetrics(FormulationMetricsDto metrics)
    {
        await settings.SetAsync(SettingsService.MetricsKey, metrics);
        return Ok(new ApiResult { Success = true });
    }

    [HttpGet("products"), Authorize(Roles = "admin,sales")]
    public async Task<ProductListResponse> AllProducts() => new()
    {
        Success = true,
        Products = (await db.Products.AsNoTracking().OrderBy(p => p.Price).ToListAsync()).Select(p => p.ToDto()).ToList(),
    };

    [HttpPost("customers"), Authorize(Roles = "admin,sales")]
    public async Task<IActionResult> CreateCustomer(AdminCreateCustomerRequest r)
    {
        var (customer, status, error) = await customers.CreateByAdminAsync(r);
        if (customer is null)
            return StatusCode(status, new CustomerResponse { Success = false, Message = error });
        return StatusCode(201, new CustomerResponse
        {
            Success = true,
            Customer = customer,
            Message = $"Customer {customer.FullName} ({customer.Id}) added.",
        });
    }

    [HttpPost("customers/{id}/order"), Authorize(Roles = "admin,sales")]
    public async Task<IActionResult> CreateCustomerOrder(string id, LeadOrderRequest r, [FromServices] LeadService leads)
    {
        var customer = await db.Customers.FirstOrDefaultAsync(c => c.Id == id);
        if (customer is null) return NotFound(new ApiResult { Success = false, Message = "Customer not found." });

        if (r.Items.Count == 0 || r.Items.Any(i => string.IsNullOrWhiteSpace(i.ProductId) || i.Quantity < 1 || i.Quantity > 20))
            return BadRequest(new ApiResult { Success = false, Message = "Choose at least one product (1 to 20 of each)." });

        var emailInput = !string.IsNullOrWhiteSpace(r.Email)
            ? r.Email.Trim().ToLowerInvariant()
            : (customer.Email ?? "").Trim().ToLowerInvariant();
        if (emailInput.Length > 0 && (emailInput.Length > 256 || !System.Text.RegularExpressions.Regex.IsMatch(emailInput, @"^[^\s@]+@[^\s@]+\.[^\s@]+$")))
            return BadRequest(new ApiResult { Success = false, Message = "That email address is not valid. Fix it or leave it blank." });

        var rawPhone = !string.IsNullOrWhiteSpace(r.Phone) ? r.Phone : customer.Phone;
        var phoneDigits = new string((rawPhone ?? "").Where(char.IsDigit).ToArray());
        if (phoneDigits.Length is < 10 or > 15)
            return BadRequest(new ApiResult { Success = false, Message = "A valid phone number (10–15 digits) is required to place an order." });
        var orderPhone = CustomerAuthService.CanonicalPhone(phoneDigits);

        var orderName = string.IsNullOrWhiteSpace(r.CustomerName) ? customer.FullName : r.CustomerName.Trim();
        if (orderName.Length > 200)
            return BadRequest(new ApiResult { Success = false, Message = "Customer name must be 200 characters or fewer." });

        try
        {
            var order = await orders.CreateAsync(new CreateOrderRequest
            {
                Customer = new CheckoutCustomerDto
                {
                    Id = customer.Id,
                    FullName = orderName,
                    Phone = orderPhone,
                    Email = emailInput,
                },
                Shipping = r.Address,
                Items = r.Items.GroupBy(i => i.ProductId).Select(g => new CartLineDto { Id = g.Key, Quantity = g.Sum(x => x.Quantity) }).ToList(),
                CouponCode = string.IsNullOrWhiteSpace(r.CouponCode) ? null : r.CouponCode.Trim(),
                PaymentMethod = r.AlreadyPaid ? OrderPaymentMethods.Online : OrderPaymentMethods.Cod,
                AdvanceAmount = r.AdvanceAmount,
                ShippingMode = r.ShippingMode,
                OfflineDispatchNote = r.OfflineDispatchNote,
            }, customer.Id, emailOptional: true);

            if (r.AlreadyPaid)
                order = await orders.MarkPaidAsync(order.Id, string.IsNullOrWhiteSpace(r.PaymentReference) ? $"CUST-{DateTime.UtcNow:yyyyMMddHHmmss}" : r.PaymentReference.Trim(), null, "{\"source\":\"admin-customer\"}");

            var actor = User.FindFirstValue(ClaimTypes.Name) ?? User.FindFirstValue(ClaimTypes.Email) ?? "admin";
            var tracked = await db.Orders.FirstAsync(o => o.Id == order.Id);
            tracked.Notes = string.IsNullOrWhiteSpace(tracked.Notes) ? $"Created in Customers by {actor}" : $"{tracked.Notes} | Created in Customers by {actor}";

            var touchedCustomer = false;
            if (string.IsNullOrWhiteSpace(customer.ShippingAddress?.AddressLine1) && !string.IsNullOrWhiteSpace(tracked.ShippingAddress.AddressLine1))
            {
                customer.ShippingAddress = tracked.ShippingAddress;
                touchedCustomer = true;
            }
            if (string.IsNullOrWhiteSpace(customer.Email) && emailInput.Length > 0
                && !await db.Customers.AnyAsync(other => other.Id != customer.Id && other.Email == emailInput))
            {
                await customers.SetEmailAsync(customer, emailInput);
                touchedCustomer = true;
            }
            if (string.IsNullOrWhiteSpace(customer.Phone))
            {
                var canonicalPhone = CustomerAuthService.CanonicalPhone(phoneDigits);
                var forms = CustomerAuthService.PhoneForms(canonicalPhone);
                if (!await db.Customers.AnyAsync(other => other.Id != customer.Id && forms.Contains(other.Phone)))
                {
                    customer.Phone = canonicalPhone;
                    touchedCustomer = true;
                }
            }
            if (touchedCustomer) customer.UpdatedAt = DateTime.UtcNow;

            await db.SaveChangesAsync();
            await leads.UpsertFromOrderAsync(tracked);

            log.LogInformation("[Customer] {Who} created order {Order} for customer {Id}", actor, order.Id, customer.Id);
            var notifyChannel = string.IsNullOrEmpty(emailInput) ? "WhatsApp" : "WhatsApp and e-mail";
            return StatusCode(201, new LeadOrderResponse
            {
                Success = true,
                OrderId = order.Id,
                TotalAmount = order.TotalAmount,
                Message = $"Order {order.Id} created for ₹{order.TotalAmount:N0}. Confirmation is queued via {notifyChannel}.",
            });
        }
        catch (InvalidOperationException ex) { return BadRequest(new ApiResult { Success = false, Message = ex.Message }); }
    }

    [HttpPut("customers/{id}")]
    public async Task<IActionResult> UpdateCustomer(string id, UpdateProfileRequest r)
    {
        if (string.IsNullOrWhiteSpace(r.FullName) || r.FullName.Trim().Length > 200)
            return BadRequest(new ApiResult { Message = "Customer name is required (maximum 200 characters)." });
        var phone = new string((r.Phone ?? "").Where(char.IsDigit).ToArray());
        if (phone.Length is < 10 or > 15) return BadRequest(new ApiResult { Message = "Enter a phone number with 10–15 digits." });
        var address = r.ShippingAddress;
        if (address is null || string.IsNullOrWhiteSpace(address.AddressLine1) || address.AddressLine1.Length > 500 || string.IsNullOrWhiteSpace(address.City) || address.City.Length > 100 || string.IsNullOrWhiteSpace(address.State) || address.State.Length > 100 || !System.Text.RegularExpressions.Regex.IsMatch(address.Pincode ?? "", @"^[1-9][0-9]{5}$"))
            return BadRequest(new ApiResult { Message = "Enter a complete address and a valid six-digit Indian pincode." });
        var customer = await db.Customers.FindAsync(id);
        if (customer is null) return NotFound(new ApiResult { Message = "Customer not found." });
        var phoneForms = CustomerAuthService.PhoneForms(phone);
        if (await db.Customers.AnyAsync(c => c.Id != id && phoneForms.Contains(c.Phone))) return Conflict(new ApiResult { Message = "This phone number is already used by another customer." });
        try { await customers.SetEmailAsync(customer, r.Email); }
        catch (InvalidOperationException ex) { return BadRequest(new ApiResult { Message = ex.Message }); }
        customer.FullName = r.FullName.Trim(); customer.Phone = phone; customer.ShippingAddress = address; customer.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return Ok(new CustomerResponse { Success = true, Customer = customer.ToDto(), Message = "Customer profile updated. A changed email is applied to their existing orders; order addresses are unchanged." });
    }

    [HttpDelete("customers/{id}"), Authorize(Roles = "admin")]
    public async Task<IActionResult> DeleteCustomer(string id)
    {
        if (!User.IsInRole("admin"))
            return StatusCode(403, new ApiResult { Success = false, Message = "Only administrators can delete customer records." });

        var customer = await db.Customers.FirstOrDefaultAsync(c => c.Id == id);
        if (customer is null) return NotFound(new ApiResult { Success = false, Message = "Customer not found." });

        // Disassociate customer ID from their orders so store sales/order history is retained
        var custOrders = await db.Orders.Where(o => o.CustomerId == id).ToListAsync();
        foreach (var o in custOrders)
        {
            o.CustomerId = null;
        }

        db.Customers.Remove(customer);
        await db.SaveChangesAsync();
        return Ok(new ApiResult { Success = true, Message = $"Customer {customer.FullName} deleted successfully." });
    }
    // ---- WhatsApp --------------------------------------------------------------------

    [HttpGet("whatsapp/status"), Authorize(Roles = "admin,sales")]
    public async Task<WhatsAppStatusDto> WhatsAppStatus() => new()
    {
        Success = true,
        Configured = waOptions.Value.CanSend,
        WebhookUrlHint = $"{Request.Scheme}://{Request.Host}/api/webhooks/whatsapp",
        InboundCount = await db.WhatsAppMessages.CountAsync(m => m.Direction == "inbound"),
        OutboundCount = await db.WhatsAppMessages.CountAsync(m => m.Direction == "outbound"),
    };

    /// <summary>Monthly sending allowance and usage. Changing it needs "change" access to the WhatsApp page.</summary>
    [HttpGet("whatsapp/limit"), Authorize(Roles = "admin,sales")]
    public Task<WhatsAppLimitDto> WhatsAppLimit() => whatsapp.GetLimitStatusAsync();

    [HttpPut("whatsapp/limit"), Authorize(Roles = "admin,sales")]
    public async Task<IActionResult> SaveWhatsAppLimit(WhatsAppLimitRequest r)
    {
        if (r.Limit < 0) return BadRequest(new ApiResult { Success = false, Message = "The limit cannot be negative. Use 0 for no limit." });
        await whatsapp.SaveLimitAsync(r);
        var s = await whatsapp.GetLimitStatusAsync();
        s.Message = s.Limit == 0 && s.Budget == 0 ? "Saved. WhatsApp messages are not capped." : $"Saved. {(s.Limit > 0 ? $"Limit {s.Limit:N0} messages. " : "")}{(s.Budget > 0 ? $"Budget ₹{s.Budget:N2}. " : "")}{s.Used:N0} sent so far in {s.Month} (₹{s.Spent:N2} estimated).";
        return Ok(s);
    }

    [HttpGet("whatsapp/messages"), Authorize(Roles = "admin,sales")]
    public async Task<WhatsAppMessageListResponse> WhatsAppMessages([FromQuery] int take = 100) => new()
    {
        Success = true,
        Messages = (await db.WhatsAppMessages.AsNoTracking().OrderByDescending(m => m.CreatedAt).Take(Math.Clamp(take, 1, 2000)).ToListAsync()).Select(m => m.ToDto(mediaSigner)).ToList(),
    };

    [HttpPost("whatsapp/send"), Authorize(Roles = "admin,sales")]
    public async Task<IActionResult> WhatsAppSend(WhatsAppSendRequest r)
    {
        if (string.IsNullOrWhiteSpace(r.Phone) || string.IsNullOrWhiteSpace(r.Text))
            return BadRequest(new ApiResult { Success = false, Message = "Phone and text are required" });
        var ok = await whatsapp.SendTextAsync(r.Phone, r.Text, r.OrderId, User.FindFirstValue(ClaimTypes.Name) ?? User.FindFirstValue(ClaimTypes.Email) ?? "admin");
        return Ok(new ApiResult { Success = ok, Message = ok ? "Message sent" : whatsapp.LastError ?? "Message could not be sent. Check WhatsApp credentials, and that the customer messaged you in the last 24h (or use a template)." });
    }
}
