using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using DigitalCurrencyAnalyzerV3.Data;
using DigitalCurrencyAnalyzerV3.Models;
using DigitalCurrencyAnalyzerV3.Services;
using OtpNet;
using QRCoder;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.Extensions.Caching.Memory;

namespace DigitalCurrencyAnalyzerV3.Endpoints;

public static class UserAuthEndpoints
{
    // DTO ها
    public record RegisterDto(string FirstName, string LastName, string Email, string Mobile, string Username, string Password);
    public record Verify2FADto(string Username, string Code);
    public record LoginDto(string Username, string Password);
    public record ChangePasswordDto(string Username, string OldPassword, string NewPassword, string Code);
    public record CheckUserRequest(string? Email, string? Username, string? Mobile);
    public record ForgotPasswordRequestDto(string Username, string Mobile);
    public record ForgotPasswordVerifyDto(string Username, string Code, string NewPassword);

    public static void MapUserAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var cache = app.ServiceProvider.GetRequiredService<IMemoryCache>();

        // پروفایل کاربر
        app.MapGet("/user/profile", [Authorize] async (HttpContext http, AppDbContext db) =>
        {
            var username = http.User.FindFirstValue(ClaimTypes.Name);
            if (string.IsNullOrEmpty(username))
                return Results.Unauthorized();

            var user = await db.Users.FirstOrDefaultAsync(u => u.Username == username);
            if (user is null)
                return Results.NotFound();

            var subscription = await db.Subscriptions
                .Where(s => s.UserId == user.Id)
                .OrderByDescending(s => s.EndDate)
                .FirstOrDefaultAsync();

            return Results.Ok(new
            {
                username = user.Username,
                firstName = user.FirstName,
                lastName = user.LastName,
                fullName = $"{user.FirstName} {user.LastName}",
                mobile = user.Mobile,
                email = user.Email,
                subscriptionType = subscription?.Type ?? "None",
                subscriptionStart = subscription?.StartDate,
                subscriptionEnd = subscription?.EndDate,
                isSubscriptionActive = subscription != null && subscription.EndDate >= DateTime.UtcNow,
                role = user.Role
            });
        });

        // بررسی یکتا بودن
        app.MapPost("/api/users/check", async (AppDbContext db, CheckUserRequest req) =>
        {
            var emailExists = !string.IsNullOrEmpty(req.Email) &&
                              await db.Users.AnyAsync(u => u.Email == req.Email);

            var usernameExists = !string.IsNullOrEmpty(req.Username) &&
                                 await db.Users.AnyAsync(u => u.Username == req.Username);

            var mobileExists = !string.IsNullOrEmpty(req.Mobile) &&
                               await db.Users.AnyAsync(u => u.Mobile == req.Mobile);

            return Results.Json(new
            {
                ok = !(emailExists || usernameExists || mobileExists),
                emailExists,
                usernameExists,
                mobileExists
            });
        });

        // فراموشی رمز عبور - مرحله اول
        app.MapPost("/api/forgot-password/request", async (AppDbContext db, ForgotPasswordRequestDto dto) =>
        {
            var user = await db.Users.FirstOrDefaultAsync(u => u.Username == dto.Username && u.Mobile == dto.Mobile);
            if (user == null)
                return Results.BadRequest(new { message = "نام کاربری یا موبایل نادرست است" });

            return Results.Ok(new { message = "کاربر یافت شد، لطفاً کد Authenticator را وارد کنید" });
        });

        // فراموشی رمز عبور - مرحله دوم
        app.MapPost("/api/forgot-password/verify", async (AppDbContext db, ForgotPasswordVerifyDto dto) =>
        {
            var user = await db.Users.FirstOrDefaultAsync(u => u.Username == dto.Username);
            if (user == null)
                return Results.NotFound(new { message = "کاربر یافت نشد" });

            if (string.IsNullOrEmpty(user.AuthenticatorSecret))
                return Results.BadRequest(new { message = "Authenticator برای این کاربر فعال نیست" });

            var totp = new Totp(Base32Encoding.ToBytes(user.AuthenticatorSecret));
            bool isValid = totp.VerifyTotp(dto.Code, out long _, VerificationWindow.RfcSpecifiedNetworkDelay);

            if (!isValid)
                return Results.BadRequest(new { message = "کد Authenticator نادرست است" });

            user.PasswordHash = dto.NewPassword; // ⚠️ بهتره هش بشه
            await db.SaveChangesAsync();

            return Results.Ok(new { message = "رمز عبور با موفقیت تغییر یافت ✅" });
        });
        // ثبت‌نام (مرحله اول: تولید QR و ذخیره موقت)
        app.MapPost("/api/register", async (RegisterDto dto, AppDbContext db) =>
        {
            var emailExists = await db.Users.AnyAsync(u => u.Email == dto.Email);
            var usernameExists = await db.Users.AnyAsync(u => u.Username == dto.Username);
            var mobileExists = await db.Users.AnyAsync(u => u.Mobile == dto.Mobile);

            if (emailExists || usernameExists || mobileExists)
            {
                return Results.BadRequest(new
                {
                    message = "ایمیل، نام کاربری یا موبایل قبلاً ثبت شده است",
                    emailExists,
                    usernameExists,
                    mobileExists
                });
            }

            var secretKey = KeyGeneration.GenerateRandomKey(20);
            var base32Secret = Base32Encoding.ToString(secretKey);

            var pendingUser = new
            {
                dto.FirstName,
                dto.LastName,
                dto.Email,
                dto.Mobile,
                dto.Username,
                dto.Password,
                Secret = base32Secret
            };

            cache.Set($"pending_{dto.Username}", pendingUser, TimeSpan.FromMinutes(10));

            string issuer = "DigitalCurrencyAnalyzer";
            string otpauthUrl = $"otpauth://totp/{issuer}:{dto.Username}?secret={base32Secret}&issuer={issuer}&digits=6";

            using var qrGenerator = new QRCodeGenerator();
            using var qrCodeData = qrGenerator.CreateQrCode(otpauthUrl, QRCodeGenerator.ECCLevel.Q);
            using var qrCode = new PngByteQRCode(qrCodeData);
            var qrBytes = qrCode.GetGraphic(20);

            string qrBase64 = Convert.ToBase64String(qrBytes);
            string qrDataUrl = $"data:image/png;base64,{qrBase64}";

            return Results.Ok(new
            {
                message = "ثبت‌نام اولیه انجام شد. لطفاً QR را اسکن کنید.",
                qrCodeUrl = qrDataUrl,
                secret = base32Secret
            });
        });

        // تأیید ۲FA (مرحله دوم ثبت‌نام)
        app.MapPost("/api/register/verify-2fa", async (AppDbContext db, Verify2FADto dto, ILoggerFactory loggerFactory) =>
        {
            var logger = loggerFactory.CreateLogger("Verify2FA");

            try
            {
                if (!cache.TryGetValue($"pending_{dto.Username}", out dynamic pendingUser))
                {
                    logger.LogWarning("Pending user not found in cache for {Username}", dto.Username);
                    return Results.BadRequest(new { message = "اطلاعات ثبت‌نام منقضی شده است" });
                }

                var totp = new Totp(Base32Encoding.ToBytes((string)pendingUser.Secret));
                bool isValid = totp.VerifyTotp(dto.Code, out long _, VerificationWindow.RfcSpecifiedNetworkDelay);

                if (!isValid)
                {
                    logger.LogWarning("Invalid 2FA code for {Username}", dto.Username);
                    return Results.BadRequest(new { message = "کد وارد شده معتبر نیست" });
                }

                var user = new User
                {
                    FirstName = pendingUser.FirstName,
                    LastName = pendingUser.LastName,
                    Email = pendingUser.Email,
                    Mobile = pendingUser.Mobile,
                    Username = pendingUser.Username,
                    PasswordHash = pendingUser.Password,
                    Role = "User",
                    CreatedAt = DateTimeOffset.UtcNow,
                    AuthenticatorSecret = pendingUser.Secret,
                    IsAuthenticatorEnabled = true
                };

                // بعد از ذخیره کاربر، یک اشتراک اولیه (مثلاً Free) هم اضافه کن
                await db.Users.AddAsync(user);
                await db.SaveChangesAsync();

                var freeSub = new Subscription
                {
                    UserId = user.Id,
                    Type = "Free",
                    StartDate = DateTime.UtcNow,
                    EndDate = DateTime.UtcNow.AddDays(3), // مثلا ۳ روز رایگان
                    Days = 3,
                    CreatedAt = DateTime.UtcNow
                };

                db.Subscriptions.Add(freeSub);
                await db.SaveChangesAsync();


                cache.Remove($"pending_{dto.Username}");

                return Results.Ok(new { message = "ثبت‌نام کامل شد ✅" });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error in verify-2fa for {Username}", dto.Username);
                return Results.Problem("خطای داخلی سرور رخ داد. لطفاً لاگ‌ها را بررسی کنید.");
            }
        });

        // ورود ساده (بدون ۲FA)
        app.MapPost("/api/login", async (AppDbContext db, IConfiguration config, LoginDto dto) =>
        {
            var user = await db.Users.FirstOrDefaultAsync(u => u.Username == dto.Username);
            if (user == null) return Results.BadRequest(new { message = "کاربر یافت نشد" });

            if (user.PasswordHash != dto.Password)
                return Results.BadRequest(new { message = "رمز عبور نادرست است" });

            var jwtSettings = config.GetSection("Jwt");
            var keyString = jwtSettings["Key"];
            if (string.IsNullOrEmpty(keyString))
                return Results.Problem("JWT Key is not configured.");

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(keyString));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Role, user.Role)
            };

            var expireMinutes = int.TryParse(jwtSettings["ExpireMinutes"], out var m) ? m : 60;

            var token = new JwtSecurityToken(
                issuer: jwtSettings["Issuer"],
                audience: jwtSettings["Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(expireMinutes),
                signingCredentials: creds
            );

            var tokenString = new JwtSecurityTokenHandler().WriteToken(token);

            return Results.Ok(new
            {
                message = "ورود موفقیت‌آمیز ✅",
                token = tokenString
            });
        });
    }
}
