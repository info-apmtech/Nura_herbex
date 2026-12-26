using System.Security.Claims;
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
[AllowAnonymous]
[Route("api")]
public class HealthController : ControllerBase
{
    [HttpGet("health")]
    public IActionResult Get([FromServices] IConfiguration config)
    {
        var isMidFit = ProjectConfig.IsMidFit(config["ProjectName"]);
        return Ok(new
        {
            status = "healthy",
            timestamp = DateTime.UtcNow,
            service = isMidFit ? "Medfits Fitness Workspace API" : "Nura Herbex Stamix Ecommerce API",
            version = "1.0.0",
        });
    }
}

[ApiController]
[AllowAnonymous]
[Route("api/products")]
public class ProductsController(ProductService products) : ControllerBase
{
    [HttpGet]
    public async Task<ProductListResponse> List() =>
        new() { Success = true, Products = (await products.ListActiveAsync()).Select(p => p.ToDto()).ToList() };
}

[ApiController]
[AllowAnonymous]
[Route("api/orders")]
[EnableRateLimiting("orders")]
public class OrdersController(OrderService orders, ProductService products, CustomerAuthService auth, ShippingGateway shipping) : ControllerBase
{
    [HttpPost("validate")]
    public async Task<IActionResult> Validate(ValidateCartRequest req)
    {
        try { return Ok((await products.CalculateAsync(req.Items, req.CouponCode)).Totals); }
        catch (Exception ex) { return BadRequest(new ApiResult { Success = false, Message = ex.Message }); }
    }

    [HttpPost]
    [HttpPost("place")]
    public async Task<IActionResult> Create(CreateOrderRequest req)
    {
        try
        {
            AuthResponse? customerAuth = null;
            string? customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            // Optional: create / sign into a Vitality account straight from checkout.
            if (!string.IsNullOrEmpty(req.Customer.Password) && req.Customer.Password.Length >= 6)
            {
                try
                {
                    var existing = await auth.FindAsync(req.Customer.Email);
                    if (existing is null)
                    {
                        customerAuth = await auth.RegisterAsync(new RegisterRequest
                        {
                            FullName = req.Customer.FullName, Email = req.Customer.Email, Phone = req.Customer.Phone,
                            Password = req.Customer.Password, ShippingAddress = req.Shipping,
                        });
                        customerId = customerAuth.Customer!.Id;
                    }
                    else
                    {
                        try
                        {
                            customerAuth = await auth.LoginAsync(new LoginRequest { EmailOrPhone = req.Customer.Email, Password = req.Customer.Password });
                            customerId = customerAuth.Customer!.Id;
                        }
                        catch { customerId = null; }
                    }
                }
                catch { /* account creation must never block the order */ }
            }

            var order = await orders.CreateAsync(req, customerId, holdUntilPaid: true);
            return StatusCode(201, new CreateOrderResponse { Success = true, OrderId = order.Id, Order = order.ToDto(), CustomerAuth = customerAuth });
        }
        catch (Exception ex) when (ex is InvalidOperationException)
        {
            return BadRequest(new ApiResult { Success = false, Message = ex.Message });
        }
    }

    /// <summary>Pincode delivery check for checkout. serviceable = null means "unknown" (no courier check available) so checkout is never blocked on an outage.</summary>
    [HttpGet("serviceability/{pincode}")]
    public async Task<IActionResult> Serviceability(string pincode)
    {
        var ok = await shipping.IsServiceableAsync(pincode);
        return Ok(new { success = true, pincode, serviceable = ok });
    }

    [HttpGet("track")]
    public async Task<IActionResult> Track([FromQuery] string? query, [FromQuery] string? id)
    {
        var q = query ?? id;
        if (string.IsNullOrWhiteSpace(q)) return BadRequest(new ApiResult { Success = false, Message = "Search query is required" });

        var order = await orders.FindByQueryAsync(q);
        if (order is null) return NotFound(new ApiResult { Success = false, Message = "No matching order found" });

        var dto = order.ToDto();
        await EnrichTrackingAsync(dto);
        return Ok(new OrderResponse { Success = true, Order = dto });
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(string id)
    {
        var order = await orders.GetAsync(id);
        return order is null ? NotFound(new ApiResult { Success = false, Message = "Order not found" }) : Ok(new OrderResponse { Success = true, Order = order.ToDto() });
    }

    private Task EnrichTrackingAsync(OrderDto dto) => shipping.EnrichTrackingAsync(dto);
}

[ApiController]
[AllowAnonymous]
[Route("api/payments")]
public class PaymentsController(PayUService payu, IOptions<StoreOptions> store, ILogger<PaymentsController> log) : ControllerBase
{
    [HttpPost("payu-initiate")]
    public async Task<IActionResult> Initiate(PayUInitiateRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.OrderId)) return BadRequest(new ApiResult { Success = false, Message = "orderId is required" });
        try
        {
            var publicBase = string.IsNullOrWhiteSpace(store.Value.ApiPublicUrl) ? $"{Request.Scheme}://{Request.Host}" : store.Value.ApiPublicUrl.TrimEnd('/');
            return Ok(await payu.InitiateAsync(req.OrderId, publicBase));
        }
        catch (InvalidOperationException ex) { return BadRequest(new ApiResult { Success = false, Message = ex.Message }); }
    }

    /// <summary>PayU form-POSTs here (surl/furl + webhook). We verify, settle, then send the browser to the web app.</summary>
    [HttpPost("payu-response")]
    [Consumes("application/x-www-form-urlencoded")]
    public async Task<IActionResult> PayUResponse([FromForm] Dictionary<string, string> form)
    {
        var front = store.Value.FrontendUrl.TrimEnd('/');
        try
        {
            var order = await payu.ProcessResponseAsync(form);
            return Redirect($"{front}/checkout?status=confirmed&orderId={Uri.EscapeDataString(order.Id)}");
        }
        catch (Exception ex)
        {
            log.LogWarning("[PayU] Callback failed: {Msg}", ex.Message);
            return Redirect($"{front}/checkout?status=failed&message={Uri.EscapeDataString(ex.Message)}");
        }
    }

    [HttpPost("/api/orders/{id}/confirm")]
    public async Task<IActionResult> Confirm(string id, Dictionary<string, string> body)
    {
        // The order reference must be part of the signed PayU response, never synthesized.
        if (body.GetValueOrDefault("udf1") != id) return BadRequest(new ApiResult { Message = "Signed payment order reference does not match." });
        return await Verify(body);
    }

    [HttpPost("verify")]
    public async Task<IActionResult> Verify(Dictionary<string, string> body)
    {
        try
        {
            var order = await payu.ProcessResponseAsync(body);
            return Ok(new OrderResponse { Success = true, Message = "Payment verified successfully via PayU", Order = order.ToDto() });
        }
        catch (InvalidOperationException ex) { return BadRequest(new ApiResult { Success = false, Message = ex.Message }); }
    }
}

[ApiController]
[Route("api/auth")]
public class AuthController(CustomerAuthService auth, OrderService orders, ShippingGateway shipping) : ControllerBase
{
    private string? CurrentId => User.FindFirstValue(ClaimTypes.NameIdentifier);

    private async Task<IActionResult> Run(Func<Task<AuthResponse>> action, int failStatus = 400)
    {
        try { return Ok(await action()); }
        catch (InvalidOperationException ex) { return StatusCode(failStatus, new AuthResponse { Success = false, Message = ex.Message }); }
    }

    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest r)
    {
        try { return StatusCode(201, await auth.RegisterAsync(r)); }
        catch (InvalidOperationException ex) { return BadRequest(new AuthResponse { Success = false, Message = ex.Message }); }
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public Task<IActionResult> Login(LoginRequest r) => Run(() => auth.LoginAsync(r), 401);

    [AllowAnonymous]
    [HttpPost("send-otp")]
    public Task<IActionResult> SendOtp(SendOtpRequest r) => Run(() => auth.SendOtpAsync(r.Email));

    [AllowAnonymous]
    [HttpPost("verify-otp")]
    public Task<IActionResult> VerifyOtp(VerifyOtpRequest r) => Run(() => auth.VerifyOtpAsync(r.Email, r.Otp), 401);

    [AllowAnonymous]
    [HttpGet("check-user")]
    public async Task<CheckUserResponse> CheckUser([FromQuery] string? query, [FromQuery] string? email, [FromQuery] string? phone)
    {
        var found = await auth.FindAsync(query ?? email ?? phone);
        return new CheckUserResponse { Exists = found is not null, FullName = found?.FullName ?? "" };
    }

    [HttpGet("me"), Authorize(Roles = "customer")]
    public async Task<IActionResult> Me()
    {
        var c = await auth.GetAsync(CurrentId ?? "");
        return c is null ? NotFound(new ApiResult { Success = false, Message = "Customer account not found" }) : Ok(new CustomerResponse { Success = true, Customer = c.ToDto() });
    }

    [HttpPut("me"), Authorize(Roles = "customer")]
    public async Task<IActionResult> UpdateMe(UpdateProfileRequest r)
    {
        try { return Ok(new CustomerResponse { Success = true, Message = "Profile updated successfully", Customer = await auth.UpdateProfileAsync(CurrentId ?? "", r) }); }
        catch (InvalidOperationException ex) { return BadRequest(new ApiResult { Success = false, Message = ex.Message }); }
    }

    [HttpPut("me/password"), Authorize(Roles = "customer")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
    {
        try
        {
            await auth.ChangePasswordAsync(CurrentId ?? "", request);
            return Ok(new ApiResult { Success = true, Message = "Your password has been updated." });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResult { Success = false, Message = ex.Message });
        }
    }

    [HttpPost("me/delete"), Authorize(Roles = "customer")]
    public async Task<IActionResult> DeleteMe([FromBody] DeleteAccountRequest request)
    {
        try
        {
            await auth.DeleteAccountAsync(CurrentId ?? "", request);
            return Ok(new ApiResult { Success = true, Message = "Your account has been permanently deleted." });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResult { Success = false, Message = ex.Message });
        }
    }
    [HttpGet("my-orders"), Authorize(Roles = "customer")]
    public async Task<IActionResult> MyOrders()
    {
        var c = await auth.GetAsync(CurrentId ?? "");
        if (c is null) return NotFound(new ApiResult { Success = false, Message = "Customer not found" });

        var list = (await orders.ListForCustomerAsync(c.Email, c.Phone, c.Id)).Select(o => o.ToDto()).ToList();
        foreach (var dto in list)
            await shipping.EnrichTrackingAsync(dto);
        return Ok(new OrderListResponse { Success = true, Count = list.Count, Orders = list });
    }

    /// <summary>Signed link to the GST invoice of one of the signed-in customer's own orders.</summary>
    [HttpGet("my-orders/{id}/invoice"), Authorize(Roles = "customer")]
    public async Task<IActionResult> MyOrderInvoice(string id, [FromServices] InvoiceService invoices)
    {
        var c = await auth.GetAsync(CurrentId ?? "");
        if (c is null) return NotFound(new ApiResult { Success = false, Message = "Customer not found" });
        var order = (await orders.ListForCustomerAsync(c.Email, c.Phone ?? "", c.Id)).FirstOrDefault(o => o.Id == id);
        if (order is null) return NotFound(new ApiResult { Success = false, Message = "Order not found" });
        if (order.FulfillmentStatus == "CANCELLED") return BadRequest(new ApiResult { Success = false, Message = "No invoice is available for a cancelled order." });
        return Ok(new ApiResult<string> { Success = true, Data = invoices.Url(order.Id) });
    }

    /// <summary>The signed-in customer cancels one of their own orders (only until the courier has collected it).</summary>
    [HttpPost("my-orders/{id}/cancel"), Authorize(Roles = "customer")]
    public async Task<IActionResult> CancelMyOrder(string id, [FromQuery] string? reason)
    {
        var c = await auth.GetAsync(CurrentId ?? "");
        if (c is null) return NotFound(new ApiResult { Success = false, Message = "Customer not found" });
        var order = (await orders.ListForCustomerAsync(c.Email, c.Phone ?? "", c.Id)).FirstOrDefault(o => o.Id == id);
        if (order is null) return NotFound(new ApiResult { Success = false, Message = "Order not found" });
        try { return Ok(new ApiResult { Success = true, Message = await orders.CancelOrderAsync(id, reason, byCustomer: true) }); }
        catch (InvalidOperationException ex) { return BadRequest(new ApiResult { Success = false, Message = ex.Message }); }
    }
}

// ---------------------------------------------------------------------------
// Public content: batch quality reports, site copy, formulation, reviews
// ---------------------------------------------------------------------------
[ApiController]
[AllowAnonymous]
[Route("api/trust-batches")]
public class TrustBatchesController(NuraDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<TrustBatchListResponse> List() => new()
    {
        Success = true,
        Batches = (await db.TrustBatches.AsNoTracking().Where(b => b.IsActive).OrderByDescending(b => b.CreatedAt).ToListAsync()).Select(b => b.ToDto()).ToList(),
    };

    [HttpGet("{batchNo}")]
    public async Task<IActionResult> Get(string batchNo)
    {
        var key = batchNo.Trim().ToUpperInvariant();
        var b = await db.TrustBatches.AsNoTracking().FirstOrDefaultAsync(x => x.IsActive && (x.BatchNo.ToUpper() == key || x.Id.ToUpper() == key));
        return b is null ? NotFound(new ApiResult { Success = false, Message = "Batch not found. Please check the batch number printed on your canister." })
                         : Ok(new TrustBatchResponse { Success = true, Batch = b.ToDto() });
    }
}

[ApiController]
[AllowAnonymous]
[Route("api/content")]
public class ContentController(SettingsService settings) : ControllerBase
{
    [HttpGet("site")]
    public async Task<SiteContent> Site() => await settings.GetAsync<SiteContent>(SettingsService.SiteContentKey) ?? SiteContent.Default();

    [HttpGet("page")]
    public async Task<PageContentDto> Page() => await settings.GetAsync<PageContentDto>(SettingsService.PageContentKey) ?? new PageContentDto();

    [HttpGet("formulation-ingredients")]
    public async Task<List<FormulationIngredientDto>> Ingredients()
    {
        var saved = await settings.GetAsync<List<FormulationIngredientDto>>(SettingsService.IngredientsKey);
        return saved is { Count: > 0 } ? saved : SettingsService.DefaultIngredients();
    }

    [HttpGet("formulation-metrics")]
    public async Task<FormulationMetricsDto> Metrics() => await settings.GetAsync<FormulationMetricsDto>(SettingsService.MetricsKey) ?? new FormulationMetricsDto();
}

[ApiController]
[Route("api/reviews")]
public class ReviewsController(NuraDbContext db) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<ReviewListResponse> List()
    {
        var reviews = await db.Reviews.AsNoTracking()
            .Where(r => r.Approved)
            .OrderByDescending(r => r.CreatedAt)
            .Take(50)
            .ToListAsync();

        var customerIds = reviews
            .Where(review => !string.IsNullOrWhiteSpace(review.CustomerId))
            .Select(review => review.CustomerId!)
            .Distinct()
            .ToList();

        var customers = customerIds.Count == 0
            ? new Dictionary<string, Customer>()
            : await db.Customers.AsNoTracking()
                .Where(customer => customerIds.Contains(customer.Id))
                .ToDictionaryAsync(customer => customer.Id);

        // Older reviews predate the customer link. Associate them only when the
        // saved reviewer name matches exactly one customer account.
        var unlinkedNames = reviews
            .Where(review => string.IsNullOrWhiteSpace(review.CustomerId))
            .Select(review => review.Name.Trim())
            .Where(name => name.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (unlinkedNames.Count > 0)
        {
            var possibleMatches = await db.Customers.AsNoTracking()
                .Where(customer => unlinkedNames.Contains(customer.FullName.Trim()))
                .ToListAsync();

            var uniqueMatches = possibleMatches
                .GroupBy(customer => customer.FullName.Trim(), StringComparer.OrdinalIgnoreCase)
                .Where(group => group.Count() == 1)
                .ToDictionary(group => group.Key, group => group.Single(), StringComparer.OrdinalIgnoreCase);

            foreach (var review in reviews.Where(review => string.IsNullOrWhiteSpace(review.CustomerId)))
            {
                if (uniqueMatches.TryGetValue(review.Name.Trim(), out var customer))
                {
                    review.CustomerId = customer.Id;
                    customers[customer.Id] = customer;
                }
            }
        }

        return new ReviewListResponse
        {
            Success = true,
            Reviews = reviews.Select(review =>
                customers.TryGetValue(review.CustomerId ?? "", out var customer)
                    ? review.ToDto(customer)
                    : review.ToDto()).ToList(),
        };
    }

    [HttpPost]
    [Authorize(Roles = "customer")]
    [EnableRateLimiting("orders")]
    public async Task<IActionResult> Create(ReviewDto r)
    {
        if (string.IsNullOrWhiteSpace(r.Body))
            return BadRequest(new ApiResult { Success = false, Message = "Review text is required" });

        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var customer = string.IsNullOrWhiteSpace(customerId)
            ? null
            : await db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == customerId);
        if (customer is null)
            return Unauthorized(new ApiResult { Success = false, Message = "Please sign in again before submitting a review." });

        db.Reviews.Add(new Review
        {
            CustomerId = customer.Id,
            Name = customer.FullName.Trim(), City = r.City?.Trim(), Rating = Math.Clamp(r.Rating, 1, 5), Title = r.Title?.Trim(), Body = r.Body.Trim(),
            Approved = false, // moderated before publishing
        });
        await db.SaveChangesAsync();
        return Ok(new ApiResult { Success = true, Message = "Thank you. Your review has been submitted for moderation." });
    }
}
