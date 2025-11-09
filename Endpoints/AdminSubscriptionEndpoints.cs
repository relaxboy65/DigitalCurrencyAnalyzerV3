using DigitalCurrencyAnalyzerV3.Data;
using DigitalCurrencyAnalyzerV3.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace DigitalCurrencyAnalyzerV3.Endpoints;

public static class AdminSubscriptionEndpoints
{
    public static void MapAdminSubscriptionEndpoints(this IEndpointRouteBuilder app)
    {
        // لیست اشتراک‌ها برای ادمین
        app.MapGet("/api/admin/subscriptions", [Authorize(Roles = "Admin")] async (AppDbContext db) =>
        {
            var subs = await db.Subscriptions
                .Include(s => s.User)
                .OrderByDescending(s => s.EndDate)
                .Select(s => new
                {
                    s.Id,
                    Username = s.User.Username,
                    s.Type,
                    s.StartDate,
                    s.EndDate,
                    s.Days,
                    s.CreatedAt,
                    s.Source,
                    s.ReceiptId
                })
                .ToListAsync();

            return Results.Ok(subs);
        });


        // لیست فیش‌ها برای ادمین
        app.MapGet("/api/admin/receipts", [Authorize(Roles = "Admin")] async (AppDbContext db) =>
        {
            var receipts = await db.PaymentReceipts
                .OrderByDescending(r => r.UploadedAt)
                .Select(r => new
                {
                    Id = r.Id,
                    Username = r.Username,
                    FilePath = r.FilePath,
                    UploadedAt = r.UploadedAt,
                    IsReviewed = r.IsReviewed,
                    Status = r.Status,
                    AdminNote = r.AdminNote,
                    DaysAdded = r.DaysAdded
        })
                .ToListAsync();

            return Results.Ok(receipts);
        });



        // تغییر وضعیت فیش
        app.MapPut("/api/admin/receipts/{id}/status", [Authorize(Roles = "Admin")] async (AppDbContext db, int id, UpdateReceiptStatusDto dto) =>
        {
            var receipt = await db.PaymentReceipts.FindAsync(id);
            if (receipt == null) return Results.NotFound();

            receipt.Status = dto.Status;
            receipt.IsReviewed = true;
            receipt.AdminNote = dto.Note;

            await db.SaveChangesAsync();
            return Results.Ok(new { message = "وضعیت فیش به‌روزرسانی شد" });
        });


        // تأیید فیش و تمدید اشتراک
        app.MapPost("/api/admin/receipts/approve", [Authorize(Roles = "Admin")] async (AppDbContext db, ApproveReceiptDto dto) =>
            {
                var receipt = await db.PaymentReceipts.FindAsync(dto.Id);
                if (receipt == null) return Results.NotFound();

                var user = await db.Users.FirstOrDefaultAsync(u => u.Username == receipt.Username);
                if (user == null) return Results.NotFound();

                var now = DateTime.UtcNow;

                var latestSub = await db.Subscriptions
                    .Where(s => s.UserId == user.Id)
                    .OrderByDescending(s => s.EndDate)
                    .FirstOrDefaultAsync();

                DateTime startDate = (latestSub != null && latestSub.EndDate >= now) ? latestSub.EndDate : now;
                DateTime endDate = startDate.AddDays(dto.Days);

                var newSub = new Subscription
                {
                    UserId = user.Id,
                    Type = "Premium",
                    StartDate = startDate,
                    EndDate = endDate,
                    Days = dto.Days,
                    CreatedAt = now,
                    Source = "receipt",
                    ReceiptId = receipt.Id
                };


                db.Subscriptions.Add(newSub);

                receipt.IsReviewed = true;
                receipt.Status = "Approved";
                receipt.DaysAdded = dto.Days;
                receipt.AdminNote = dto.Note ?? $"تمدید شد به مدت {dto.Days} روز";

                await db.SaveChangesAsync();

                return Results.Ok(new { message = "اشتراک کاربر تمدید شد" });
            });

        // رد فیش
        app.MapPost("/api/admin/receipts/reject", [Authorize(Roles = "Admin")] async (AppDbContext db, RejectReceiptDto dto) =>
        {
            var receipt = await db.PaymentReceipts.FindAsync(dto.Id);
            if (receipt == null) return Results.NotFound();

            receipt.IsReviewed = true;
            receipt.Status = "Rejected";
            receipt.DaysAdded = 0;
            receipt.AdminNote = dto.Note ?? "فیش نامعتبر است";

            await db.SaveChangesAsync();

            return Results.Ok(new { message = "فیش رد شد" });
        });
    }

    public record ApproveReceiptDto(int Id, int Days, string? Note);
    public record UpdateReceiptStatusDto(string Status, string? Note);

}
