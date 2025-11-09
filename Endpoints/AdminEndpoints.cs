using DigitalCurrencyAnalyzerV3.Data;
using DigitalCurrencyAnalyzerV3.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using static DigitalCurrencyAnalyzerV3.Endpoints.AdminSubscriptionEndpoints;

namespace DigitalCurrencyAnalyzerV3.Endpoints;

public static class AdminEndpoints
{
    public static void MapAdminEndpoints(this IEndpointRouteBuilder app)
    {
        var admin = app.MapGroup("/admin").RequireAuthorization(new AuthorizeAttribute { Roles = "Admin" });

        // =========================
        // Users CRUD (بدون فیلدهای اشتراک)
        // =========================
        admin.MapGet("/users", async (AppDbContext db) =>
        {
            var now = DateTime.UtcNow;

            var users = await db.Users
                .Select(u => new
                {
                    u.Id,
                    u.Username,
                    u.Email,
                    u.Role,
                    u.FirstName,
                    u.LastName,
                    u.Mobile,
                    u.CreatedAt,
                    u.UpdatedAt,

                    // آخرین اشتراک (بزرگ‌ترین تاریخ پایان)
                    LatestSub = db.Subscriptions
                        .Where(s => s.UserId == u.Id)
                        .OrderByDescending(s => s.EndDate)
                        .FirstOrDefault()
                })
                .ToListAsync();

            var result = users.Select(u =>
            {
                string? type = null;
                DateTime? end = null;

                if (u.LatestSub != null)
                {
                    if (u.LatestSub.EndDate >= now)
                    {
                        // اشتراک فعال
                        type = u.LatestSub.Type;
                        end = u.LatestSub.EndDate;
                    }
                    else
                    {
                        // اشتراک منقضی
                        type = "Expired";
                        end = u.LatestSub.EndDate;
                    }
                }

                return new
                {
                    u.Id,
                    u.Username,
                    u.Email,
                    u.Role,
                    u.FirstName,
                    u.LastName,
                    u.Mobile,
                    u.CreatedAt,
                    u.UpdatedAt,
                    SubscriptionType = type,
                    SubscriptionEnd = end
                };
            });

            return Results.Ok(result);
        });



        admin.MapGet("/users/{id:int}", async (AppDbContext db, int id) =>
        {
            var now = DateTime.UtcNow;

            var user = await db.Users
                .Where(u => u.Id == id)
                .Select(u => new
                {
                    u.Id,
                    u.Username,
                    u.Email,
                    u.Role,
                    u.FirstName,
                    u.LastName,
                    u.Mobile,
                    u.CreatedAt,
                    u.UpdatedAt,
                    Subscriptions = db.Subscriptions
                        .Where(s => s.UserId == u.Id)
                        .OrderByDescending(s => s.EndDate)
                        .ToList()
                })
                .FirstOrDefaultAsync();

            if (user is null)
                return Results.NotFound();

            // پیدا کردن بزرگ‌ترین تاریخ پایان
            var latestSub = user.Subscriptions.FirstOrDefault();
            if (latestSub != null)
            {
                foreach (var s in user.Subscriptions)
                {
                    if (s.EndDate > latestSub.EndDate)
                        latestSub = s;
                }
            }

            string? subType = null;
            DateTime? subEnd = null;
            bool isSubscriptionActive = false;

            if (latestSub != null)
            {
                subType = latestSub.Type;
                subEnd = latestSub.EndDate;
                isSubscriptionActive = latestSub.EndDate >= now;
            }

            return Results.Ok(new
            {
                user.Id,
                user.Username,
                user.Email,
                user.Role,
                user.FirstName,
                user.LastName,
                user.Mobile,
                user.CreatedAt,
                user.UpdatedAt,
                SubscriptionType = subType,
                SubscriptionEnd = subEnd,
                IsSubscriptionActive = isSubscriptionActive,
                Subscriptions = user.Subscriptions // برای نمایش تاریخچه کامل
            });
        });


        admin.MapPost("/users", async (AppDbContext db, User user) =>
        {
            db.Users.Add(user);
            await db.SaveChangesAsync();
            return Results.Created($"/admin/users/{user.Id}", user);
        });

        admin.MapPut("/users/{id:int}", async (AppDbContext db, int id, User updated) =>
        {
            var user = await db.Users.FindAsync(id);
            if (user is null) return Results.NotFound();

            user.FirstName = updated.FirstName;
            user.LastName = updated.LastName;
            user.Mobile = updated.Mobile;
            user.Email = updated.Email;
            user.Username = updated.Username;
            user.PasswordHash = updated.PasswordHash;
            user.Role = updated.Role;
            user.UpdatedAt = DateTimeOffset.UtcNow;

            await db.SaveChangesAsync();
            return Results.NoContent();
        });


        admin.MapDelete("/users/{id:int}", async (AppDbContext db, int id) =>
        {
            var user = await db.Users.FindAsync(id);
            if (user is null) return Results.NotFound();

            db.Users.Remove(user);
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        // =========================
        // Subscriptions مدیریت
        // =========================
        admin.MapGet("/users/{id:int}/subscriptions", async (AppDbContext db, int id) =>
        {
            var subs = await db.Subscriptions
                .Where(s => s.UserId == id)
                .OrderByDescending(s => s.EndDate)
                .ToListAsync();

            return Results.Ok(subs);
        });

        admin.MapPost("/users/{id:int}/subscriptions", async (AppDbContext db, int id, Subscription sub) =>
        {
            sub.UserId = id;
            sub.CreatedAt = DateTime.UtcNow;
            db.Subscriptions.Add(sub);
            await db.SaveChangesAsync();
            return Results.Created($"/admin/users/{id}/subscriptions/{sub.Id}", sub);
        });


        // =========================
        // Symbols CRUD
        // =========================
        admin.MapGet("/symbols", async (AppDbContext db) =>
        {
            return await db.Symbols.AsNoTracking().ToListAsync();
        });

        admin.MapGet("/symbols/{id:int}", async (AppDbContext db, int id) =>
        {
            var symbol = await db.Symbols.FindAsync(id);
            return symbol is not null ? Results.Ok(symbol) : Results.NotFound();
        });

        admin.MapPost("/symbols", async (AppDbContext db, Symbol symbol) =>
        {
            db.Symbols.Add(symbol);
            await db.SaveChangesAsync();
            return Results.Created($"/admin/symbols/{symbol.Id}", symbol);
        });

        admin.MapPut("/symbols/{id:int}", async (AppDbContext db, int id, Symbol updated) =>
        {
            var symbol = await db.Symbols.FindAsync(id);
            if (symbol is null) return Results.NotFound();

            symbol.SymbolCode = updated.SymbolCode;
            symbol.DisplayName = updated.DisplayName;
            symbol.IsFreeApiAvailable = updated.IsFreeApiAvailable;
            symbol.IsActive = updated.IsActive;
            symbol.UpdatedAt = DateTimeOffset.UtcNow;

            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        admin.MapDelete("/symbols/{id:int}", async (AppDbContext db, int id) =>
        {
            var symbol = await db.Symbols.FindAsync(id);
            if (symbol is null) return Results.NotFound();

            db.Symbols.Remove(symbol);
            await db.SaveChangesAsync();
            return Results.NoContent();
        });
    }
}
