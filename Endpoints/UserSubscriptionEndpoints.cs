using DigitalCurrencyAnalyzerV3.Data;
using DigitalCurrencyAnalyzerV3.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc; // این namespace لازمه

namespace DigitalCurrencyAnalyzerV3.Endpoints;

public static class UserSubscriptionEndpoints
{
    public static void MapUserSubscriptionEndpoints(this IEndpointRouteBuilder app)
    {
        // ✅ وضعیت اشتراک
        app.MapGet("/api/subscription/status", [Authorize] async (HttpContext http, AppDbContext db) =>
        {
            var username = http.User.FindFirstValue(ClaimTypes.Name);
            if (string.IsNullOrEmpty(username))
                return Results.Unauthorized();

            var user = await db.Users.FirstOrDefaultAsync(u => u.Username == username);
            if (user == null)
                return Results.NotFound();

            var subscription = await db.Subscriptions
                .Where(s => s.UserId == user.Id)
                .OrderByDescending(s => s.EndDate)
                .FirstOrDefaultAsync();

            var now = DateTime.UtcNow;
            var active = subscription != null && subscription.EndDate >= now;

            return Results.Ok(new
            {
                username = user.Username,
                type = subscription?.Type ?? "None",
                start = subscription?.StartDate,
                end = subscription?.EndDate,
                active
            });
        });

        // ✅ تاریخچه اشتراک‌ها
        app.MapGet("/api/subscription/history", [Authorize] async (HttpContext http, AppDbContext db) =>
        {
            var username = http.User.FindFirstValue(ClaimTypes.Name);
            if (string.IsNullOrEmpty(username))
                return Results.Unauthorized();

            var user = await db.Users.FirstOrDefaultAsync(u => u.Username == username);
            if (user == null)
                return Results.NotFound();

            var history = await db.Subscriptions
                .Where(s => s.UserId == user.Id)
                .OrderByDescending(s => s.StartDate)
                .Select(s => new
                {
                    type = s.Type,
                    startDate = s.StartDate,
                    endDate = s.EndDate,
                    days = s.Days,
                    createdAt = s.CreatedAt
                })
                .ToListAsync();

            return Results.Ok(history);
        });

        // آپلود فیش واریزی
        // آپلود فیش واریزی
        app.MapPost("/api/subscription/upload", [Authorize] async (HttpContext http, AppDbContext db, IFormFile file) =>
        {
            var username = http.User.FindFirstValue(ClaimTypes.Name);
            if (string.IsNullOrEmpty(username))
                return Results.Unauthorized();

            if (file == null || file.Length == 0)
                return Results.BadRequest(new { message = "فایلی انتخاب نشده است" });

            var allowed = new[] { "image/png", "image/jpeg", "image/jpg", "application/pdf" };
            if (!allowed.Contains(file.ContentType))
                return Results.BadRequest(new { message = "فرمت فایل مجاز نیست (PNG, JPG, PDF)" });

            var uploads = Path.Combine("wwwroot", "receipts");
            Directory.CreateDirectory(uploads);

            var safeName = Path.GetFileName(file.FileName);
            var uniqueName = $"{Guid.NewGuid()}_{safeName}";
            var filePath = Path.Combine(uploads, uniqueName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            var receipt = new PaymentReceipt
            {
                Username = username,
                FilePath = $"/receipts/{uniqueName}",
                UploadedAt = DateTime.UtcNow,
                IsReviewed = false,
                Status = "Pending",
                AdminNote = null
            };

            db.PaymentReceipts.Add(receipt);
            await db.SaveChangesAsync();

            return Results.Ok(new { message = "✅ فیش با موفقیت ارسال شد و در انتظار بررسی ادمین است" });
        })
        .DisableAntiforgery(); // 👈 این خط ضدجعل رو فقط برای این اندپوینت غیرفعال می‌کنه


        // لیست فیش‌های کاربر
        app.MapGet("/api/subscription/receipts", [Authorize] async (HttpContext http, AppDbContext db) =>
        {
            var username = http.User.FindFirstValue(ClaimTypes.Name);
            if (string.IsNullOrEmpty(username))
                return Results.Unauthorized();

            var receipts = await db.PaymentReceipts
                .Where(r => r.Username == username)
                .OrderByDescending(r => r.UploadedAt)
                .Select(r => new
                {
                    r.Id,
                    r.FilePath,
                    r.UploadedAt,
                    r.IsReviewed,
                    r.AdminNote,
                    r.Status
                })
                .ToListAsync();

            return Results.Ok(receipts);
        });

    }
}
