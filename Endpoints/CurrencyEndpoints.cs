using Microsoft.EntityFrameworkCore;
using DigitalCurrencyAnalyzerV3.Data;   // جایی که DbContext تعریف شده
using DigitalCurrencyAnalyzerV3.Models;

namespace DigitalCurrencyAnalyzerV3.Endpoints;

public static class CurrencyEndpoints
{
    public static void MapCurrencyEndpoints(this WebApplication app)
    {
        // GET /api/currencies
        app.MapGet("/api/currencies", async (AppDbContext db) =>
        {
            var list = await db.Symbols
                .Where(s => s.IsActive) // فقط ارزهای فعال
                .OrderBy(s => s.DisplayName)
                .Select(s => new {
                    symbol = s.SymbolCode,
                    name = string.IsNullOrEmpty(s.DisplayName) ? s.SymbolCode : s.DisplayName
                })
                .ToListAsync();

            return Results.Ok(list);
        });

    }
}
