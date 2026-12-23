using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Nuraherbex.Api.Data;
using Nuraherbex.Shared.Models;

namespace Nuraherbex.Api.Services;

public class CustomerAuthService(NuraDbContext db, TokenService tokens, EmailService email, IMemoryCache cache, OrderService orders)
{
    private static string Digits(string? s) => new((s ?? "").Where(char.IsDigit).ToArray());

    internal static string Last10(string? phone)
    {
        var d = Digits(phone);
        return d.Length > 10 ? d[^10..] : d;
    }

    internal static string CanonicalPhone(string digits) =>
        digits.Length == 12 && digits.StartsWith("91") ? digits[2..]
        : digits.Length == 11 && digits[0] == '0' ? digits[1..]
        : digits;

    internal static string[] PhoneForms(string? phone)
    {
        var d = Digits(phone);
        if (d.Length == 0) return [];
        var set = new HashSet<string>(StringComparer.Ordinal) { d };
        if (d.Length == 10 || (d.Length == 12 && d.StartsWith("91")) || (d.Length == 11 && d[0] == '0'))
        {
            var l10 = d[^10..];
            set.Add(l10);
            set.Add("91" + l10);
            set.Add("0" + l10);
        }
        return set.ToArray();
    }

    public async Task<Customer?> FindAsync(string? query)
    {
        var q = (query ?? "").Trim().ToLowerInvariant();
        if (q.Length == 0) return null;
        var d = Digits(q);
        return await db.Customers.FirstOrDefaultAsync(c => c.Email == q || (d.Length >= 10 && c.Phone == d));
    }

    public Task<Customer?> GetAsync(string id) => db.Customers.FirstOrDefaultAsync(c => c.Id == id);

    public async Task<AuthResponse> RegisterAsync(RegisterRequest r)
    {
        if (string.IsNullOrWhiteSpace(r.FullName)) throw new InvalidOperationException("Full name is required");
        if (string.IsNullOrWhiteSpace(r.Email)) throw new InvalidOperationException("Email address is required");
        if (string.IsNullOrWhiteSpace(r.Phone)) throw new InvalidOperationException("Phone number is required");
        if (string.IsNullOrEmpty(r.Password) || r.Password.Length < 6) throw new InvalidOperationException("Password must be at least 6 characters");

        var mail = r.Email.Trim().ToLowerInvariant();
        var phone = Digits(r.Phone);
        if (await db.Customers.AnyAsync(c => c.Email == mail))
            throw new InvalidOperationException("An account with this email address already exists. Please sign in instead.");
        if (await db.Customers.AnyAsync(c => c.Phone == phone))
            throw new InvalidOperationException("An account with this phone number already exists. Please sign in instead.");

        var customer = new Customer
        {
            Id = $"CUST-{Random.Shared.Next(100000, 999999)}", FullName = r.FullName.Trim(), Email = mail, Phone = phone,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(r.Password), ShippingAddress = r.ShippingAddress ?? new(),
        };
        db.Customers.Add(customer);
        await db.SaveChangesAsync();
        return new AuthResponse { Success = true, Message = "Welcome to Nura Herbex! Your account has been created.", Customer = customer.ToDto(), Token = tokens.CreateCustomerToken(customer) };
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest r)
    {
        if (string.IsNullOrWhiteSpace(r.EmailOrPhone)) throw new InvalidOperationException("Email or phone number is required");
        if (string.IsNullOrEmpty(r.Password)) throw new InvalidOperationException("Password is required");

        var c = await FindAsync(r.EmailOrPhone) ?? throw new InvalidOperationException("No account found with this email or phone number. Please create an account.");
        if (!BCrypt.Net.BCrypt.Verify(r.Password, c.PasswordHash)) throw new InvalidOperationException("Incorrect password. Please verify and try again.");
        return new AuthResponse { Success = true, Message = "Signed in successfully", Customer = c.ToDto(), Token = tokens.CreateCustomerToken(c) };
    }

    // ---- Email OTP -----------------------------------------------------------------

    private static string OtpKey(string email) => $"otp:{email}";

    public async Task<AuthResponse> SendOtpAsync(string? emailAddress)
    {
        var mail = (emailAddress ?? "").Trim().ToLowerInvariant();
        if (mail.Length == 0) throw new InvalidOperationException("Email address is required");
        if (!System.Text.RegularExpressions.Regex.IsMatch(mail, @"^[^\s@]+@[^\s@]+\.[^\s@]+$"))
            throw new InvalidOperationException("Please enter a valid email address");

        var otp = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        var existing = await FindAsync(mail);

        // A previous code must not remain usable when a resend fails. Only activate
        // this code after the email provider has accepted the message.
        cache.Remove(OtpKey(mail));
        var sent = await email.SendOtpAsync(mail, otp, existing?.FullName ?? "Valued Patron");
        if (!sent)
            throw new InvalidOperationException("We couldn't send a login code to that email right now. Please try again shortly. If the problem continues, contact Nura Herbex support.");

        cache.Set(OtpKey(mail), otp, TimeSpan.FromMinutes(10));
        return new AuthResponse { Success = true, Message = $"A 6-digit login code was sent to {mail}. Check your inbox and spam folder.", Email = mail };
    }

    public async Task<AuthResponse> VerifyOtpAsync(string? emailAddress, string? otp)
    {
        if (string.IsNullOrWhiteSpace(emailAddress) || string.IsNullOrWhiteSpace(otp)) throw new InvalidOperationException("Email and verification code are required");
        var mail = emailAddress.Trim().ToLowerInvariant();

        if (!cache.TryGetValue(OtpKey(mail), out string? expected))
            throw new InvalidOperationException("No active verification code found for this email (or it has expired). Please click Resend Code.");
        if (!CryptographicOperations.FixedTimeEquals(System.Text.Encoding.UTF8.GetBytes(expected ?? ""), System.Text.Encoding.UTF8.GetBytes(otp.Trim())))
            throw new InvalidOperationException("Invalid verification code. Please check and try again.");
        cache.Remove(OtpKey(mail));

        var c = await FindAsync(mail);
        if (c is null)
        {
            var prefix = mail.Split('@')[0].Replace('.', ' ').Replace('_', ' ');
            c = new Customer
            {
                Id = $"CUST-{Random.Shared.Next(100000, 999999)}", FullName = char.ToUpper(prefix[0]) + prefix[1..], Email = mail, Phone = "",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(Convert.ToBase64String(RandomNumberGenerator.GetBytes(12))),
            };
            db.Customers.Add(c);
            await db.SaveChangesAsync();
        }
        return new AuthResponse { Success = true, Message = "Email verified. Signed in successfully!", Customer = c.ToDto(), Token = tokens.CreateCustomerToken(c) };
    }

    public async Task<CustomerDto> UpdateProfileAsync(string id, UpdateProfileRequest r)
    {
        var c = await GetAsync(id) ?? throw new InvalidOperationException("Customer not found");
        if (r.FullName is not null)
        {
            if (string.IsNullOrWhiteSpace(r.FullName) || r.FullName.Trim().Length > 200)
                throw new InvalidOperationException("Full name is required (maximum 200 characters).");
            c.FullName = r.FullName.Trim();
        }
        await SetEmailAsync(c, r.Email);
        if (!string.IsNullOrWhiteSpace(r.Phone))
        {
            var phone = Digits(r.Phone);
            if (phone.Length is < 10 or > 15) throw new InvalidOperationException("Enter a phone number with 10–15 digits.");
            if (await db.Customers.AnyAsync(other => other.Id != id && other.Phone == phone))
                throw new InvalidOperationException("This phone number is already used by another account.");
            c.Phone = phone;
        }
        if (r.ProfileImageData is not null)
            c.ProfileImageData = string.IsNullOrEmpty(r.ProfileImageData) ? null : ValidateProfileImageData(r.ProfileImageData);
        if (r.ShippingAddress is { } a)
        {
            var cur = c.ShippingAddress;
            c.ShippingAddress = new AddressDto
            {
                AddressLine1 = string.IsNullOrWhiteSpace(a.AddressLine1) ? cur.AddressLine1 : a.AddressLine1,
                AddressLine2 = a.AddressLine2 ?? cur.AddressLine2,
                City = string.IsNullOrWhiteSpace(a.City) ? cur.City : a.City,
                State = string.IsNullOrWhiteSpace(a.State) ? cur.State : a.State,
                Pincode = string.IsNullOrWhiteSpace(a.Pincode) ? cur.Pincode : a.Pincode,
                Country = string.IsNullOrWhiteSpace(a.Country) ? cur.Country : a.Country,
            };
        }
        c.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return c.ToDto();
    }

    /// <summary>
    /// Validates and applies a new sign-in email (no-op when empty or unchanged). Orders belong to their
    /// customer by email address, so the new address is carried over to the customer's existing orders —
    /// order history stays visible and status emails keep reaching the customer. The caller saves changes.
    /// </summary>
    public async Task<bool> SetEmailAsync(Customer customer, string? email)
    {
        if (string.IsNullOrWhiteSpace(email)) return false;
        var mail = email.Trim().ToLowerInvariant();
        if (mail.Length > 256) throw new InvalidOperationException("Email address is too long (maximum 256 characters).");
        if (!System.Text.RegularExpressions.Regex.IsMatch(mail, @"^[^\s@]+@[^\s@]+\.[^\s@]+$"))
            throw new InvalidOperationException("Please enter a valid email address.");
        if (await db.Customers.AnyAsync(other => other.Id != customer.Id && other.Email == mail))
            throw new InvalidOperationException("This email address is already used by another account.");
        if (string.Equals(customer.Email, mail, StringComparison.Ordinal)) return false;

        var previous = customer.Email;
        customer.Email = mail;
        var linked = await db.Orders.Where(o =>
            o.CustomerId == customer.Id ||
            (string.IsNullOrEmpty(o.CustomerId) && !string.IsNullOrWhiteSpace(previous) && o.CustomerEmail == previous)).ToListAsync();
        foreach (var order in linked)
            order.CustomerEmail = mail;
        return true;
    }

    public async Task ChangePasswordAsync(string id, ChangePasswordRequest request)
    {
        if (string.IsNullOrEmpty(request.CurrentPassword))
            throw new InvalidOperationException("Enter your current password.");
        if (string.IsNullOrEmpty(request.NewPassword) || request.NewPassword.Length < 8)
            throw new InvalidOperationException("Your new password must contain at least 8 characters.");
        if (Encoding.UTF8.GetByteCount(request.NewPassword) > 72)
            throw new InvalidOperationException("Your new password is too long. Use no more than 72 UTF-8 bytes.");

        var customer = await GetAsync(id) ?? throw new InvalidOperationException("Customer account not found.");
        if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, customer.PasswordHash))
            throw new InvalidOperationException("Your current password is incorrect.");
        if (BCrypt.Net.BCrypt.Verify(request.NewPassword, customer.PasswordHash))
            throw new InvalidOperationException("Choose a new password that differs from your current password.");

        customer.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        customer.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Permanently deletes the signed-in customer account while preserving statutory order/invoice records
    /// with the customer foreign key unlinked.
    /// </summary>
    public async Task DeleteAccountAsync(string id, DeleteAccountRequest? request)
    {
        if (!string.Equals(request?.Confirmation?.Trim(), "DELETE", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Type DELETE to confirm permanent account deletion.");

        var customer = await GetAsync(id) ?? throw new InvalidOperationException("Customer account not found.");

        var linkedOrders = await db.Orders.Where(o => o.CustomerId == id).ToListAsync();
        foreach (var order in linkedOrders)
            order.CustomerId = null;

        var linkedReviews = await db.Reviews.Where(r => r.CustomerId == id).ToListAsync();
        foreach (var review in linkedReviews)
            review.CustomerId = null;

        var linkedLeads = await db.Leads.Where(l => l.CustomerId == id).ToListAsync();
        foreach (var lead in linkedLeads)
            lead.CustomerId = null;

        db.Customers.Remove(customer);
        await db.SaveChangesAsync();
    }

    private static string ValidateProfileImageData(string dataUrl)
    {
        const int maxBytes = 512 * 1024;
        var separator = dataUrl.IndexOf(',');
        if (separator < 0)
            throw new InvalidOperationException("The profile photo format is invalid.");

        var mime = dataUrl[..separator].ToLowerInvariant() switch
        {
            "data:image/jpeg;base64" => "image/jpeg",
            "data:image/png;base64" => "image/png",
            "data:image/webp;base64" => "image/webp",
            _ => throw new InvalidOperationException("Upload a JPG, PNG, or WebP profile photo."),
        };
        var encoded = dataUrl[(separator + 1)..];
        if (encoded.Length > ((maxBytes + 2) / 3 * 4))
            throw new InvalidOperationException("The compressed profile photo must be 512 KB or smaller.");

        byte[] bytes;
        try { bytes = Convert.FromBase64String(encoded); }
        catch (FormatException) { throw new InvalidOperationException("The profile photo data is invalid."); }
        if (bytes.Length == 0 || bytes.Length > maxBytes)
            throw new InvalidOperationException("The compressed profile photo must be 512 KB or smaller.");

        var valid = mime switch
        {
            "image/jpeg" => bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF,
            "image/png" => bytes.AsSpan().StartsWith(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
            "image/webp" => bytes.Length >= 12 && Encoding.ASCII.GetString(bytes, 0, 4) == "RIFF" && Encoding.ASCII.GetString(bytes, 8, 4) == "WEBP",
            _ => false,
        };
        if (!valid) throw new InvalidOperationException("The uploaded file is not a valid supported image.");
        return dataUrl;
    }
    public async Task<(CustomerDto? Customer, int ErrorStatus, string? Error)> CreateByAdminAsync(AdminCreateCustomerRequest r)
    {
        var name = (r.FullName ?? "").Trim();
        if (name.Length == 0)
            return (null, 400, "Customer name is required.");
        if (name.Length > 200)
            return (null, 400, "Customer name must be 200 characters or fewer.");

        var rawDigits = Digits(r.Phone);
        if (rawDigits.Length is < 10 or > 15)
            return (null, 400, "Enter a valid phone number with 10–15 digits.");
        var phone = CanonicalPhone(rawDigits);
        if (phone.Length is < 10 or > 15)
            return (null, 400, "Enter a valid phone number with 10–15 digits.");
        var forms = PhoneForms(phone);
        if (await db.Customers.AnyAsync(c => forms.Contains(c.Phone)))
            return (null, 409, "A customer with this phone number already exists.");

        var mail = (r.Email ?? "").Trim().ToLowerInvariant();
        if (mail.Length > 0)
        {
            if (mail.Length > 256 || !System.Text.RegularExpressions.Regex.IsMatch(mail, @"^[^\s@]+@[^\s@]+\.[^\s@]+$"))
                return (null, 400, "Please enter a valid email address (or leave it blank).");
            if (await db.Customers.AnyAsync(c => c.Email == mail))
                return (null, 409, "A customer with this email address already exists.");
        }

        var address = new AddressDto();
        if (r.ShippingAddress is { } a)
        {
            var line1 = (a.AddressLine1 ?? "").Trim();
            var line2 = (a.AddressLine2 ?? "").Trim();
            var city = (a.City ?? "").Trim();
            var state = (a.State ?? "").Trim();
            var pin = (a.Pincode ?? "").Trim();
            if (line1.Length > 0 || line2.Length > 0 || city.Length > 0 || state.Length > 0 || pin.Length > 0)
            {
                if (line1.Length == 0 || line1.Length > 500 || line2.Length > 500 || city.Length == 0 || city.Length > 100 || state.Length == 0 || state.Length > 100 || !System.Text.RegularExpressions.Regex.IsMatch(pin, @"^[1-9][0-9]{5}$"))
                    return (null, 400, "If adding an address, enter Address line 1, City, State, and a valid 6-digit Indian pincode (or leave all address fields blank).");
                address = new AddressDto
                {
                    AddressLine1 = line1,
                    AddressLine2 = line2,
                    City = city,
                    State = state,
                    Pincode = pin,
                    Country = string.IsNullOrWhiteSpace(a.Country) ? "India" : a.Country.Trim(),
                };
            }
        }

        string id;
        do { id = $"CUST-{RandomNumberGenerator.GetInt32(100000, 1000000)}"; }
        while (await db.Customers.AnyAsync(c => c.Id == id));

        var customer = new Customer
        {
            Id = id,
            FullName = name,
            Email = mail,
            Phone = phone,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(Convert.ToBase64String(RandomNumberGenerator.GetBytes(12))),
            ShippingAddress = address,
        };
        db.Customers.Add(customer);
        await db.SaveChangesAsync();
        return (customer.ToDto(), 0, null);
    }

    public async Task<List<AdminCustomerDto>> ListForAdminAsync()
    {
        var customers = await db.Customers.AsNoTracking().OrderByDescending(c => c.CreatedAt).ToListAsync();
        var all = await orders.ListAllAsync();
        var leads = await db.Leads.AsNoTracking().Select(l => new { l.Phone, l.AssignedToEmployeeId, l.ConvertedByEmployeeId }).ToListAsync();
        var employees = await db.Employees.AsNoTracking().ToDictionaryAsync(e => e.Id, e => e.Name);

        return customers.Select(c =>
        {
            var cEmail = (c.Email ?? "").Trim().ToLowerInvariant();
            var cPhone = Last10(c.Phone);
            var lead = leads.FirstOrDefault(l => Last10(l.Phone) == cPhone);
            var empId = lead?.ConvertedByEmployeeId ?? lead?.AssignedToEmployeeId;
            var salesperson = empId != null ? employees.GetValueOrDefault(empId.Value) : null;

            var mine = all.Where(o =>
            {
                if (!string.IsNullOrEmpty(o.CustomerId))
                    return o.CustomerId == c.Id;
                var emailMatch = cEmail != "" && string.Equals(o.CustomerEmail, cEmail, StringComparison.OrdinalIgnoreCase);
                var phoneMatch = cPhone.Length >= 10 && Last10(o.CustomerPhone) == cPhone;
                return emailMatch || phoneMatch;
            }).ToList();
            var dto = c.ToDto();
            return new AdminCustomerDto
            {
                Id = dto.Id, FullName = dto.FullName, Email = dto.Email, Phone = dto.Phone, ShippingAddress = dto.ShippingAddress,
                CreatedAt = dto.CreatedAt, UpdatedAt = dto.UpdatedAt,
                OrdersCount = mine.Count, TotalSpent = mine.Sum(o => o.TotalAmount),
                LastOrderDate = mine.FirstOrDefault()?.CreatedAt, LastOrderId = mine.FirstOrDefault()?.Id,
                Orders = mine.Select(o => o.ToDto()).ToList(),
                SalespersonId = empId,
                SalespersonName = salesperson,
            };
        }).ToList();
    }
}
