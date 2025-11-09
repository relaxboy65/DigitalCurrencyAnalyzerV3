using DigitalCurrencyAnalyzerV3.Data;
using DigitalCurrencyAnalyzerV3.Models;
using DigitalCurrencyAnalyzerV3.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DigitalCurrencyAnalyzerV3.Endpoints;

public static class AnalyzerEndpoints
{
    public static void MapAnalyzerEndpoints(this IEndpointRouteBuilder app)
    {
        // 📊 اندپوینت تحلیل چند تایم‌فریم
        app.MapPost("/api/analysis/run", async (
            AnalyzerService analyzerService,
            [FromBody] AnalysisRequest req) =>
        {
            var results = new List<AnalysisResult>();

            if (req == null || string.IsNullOrWhiteSpace(req.Symbol) || req.Timeframes == null || req.Timeframes.Count == 0)
                return Results.BadRequest(new { message = "درخواست نامعتبر: نماد یا تایم‌فریم مشخص نشده است." });

            foreach (var tf in req.Timeframes)
            {
                // نگاشت تایم‌فریم‌ها به فرمت accepted توسط TwelveDataClient
                string label = tf switch
                {
                    "5min" => "5min",
                    "15min" => "15min",
                    "30min" => "30min",
                    "1h" => "1h",
                    "4h" => "4h",
                    _ => tf
                };

                try
                {
                    var candles = await analyzerService.Client.GetHistoricAsync(req.Symbol, label, 300);
                    if (candles == null || candles.Count == 0)
                    {
                        results.Add(new AnalysisResult
                        {
                            Symbol = req.Symbol,
                            Timeframe = label,
                            Signal = "⚠️ داده یافت نشد",
                            Verdict = "داده کافی نیست"
                        });
                        continue;
                    }

                    var res = analyzerService.TimeframeAnalyzer.AnalyzeSingleTimeframe(req.Symbol, label, candles);
                    results.Add(res);
                }
                catch (Exception ex)
                {
                    results.Add(new AnalysisResult
                    {
                        Symbol = req.Symbol,
                        Timeframe = label,
                        Signal = "⚠️ خطا در تحلیل",
                        Verdict = ex.Message
                    });
                }
            }

            // محاسبه سیگنال نهایی
            int longs = results.Count(r => r.Signal != null && r.Signal.Contains("LONG"));
            int shorts = results.Count(r => r.Signal != null && r.Signal.Contains("SHORT"));
            string finalSignal = "🤔 بدون قطعیت (HOLD)";
            if (longs > shorts && longs >= 2) finalSignal = "✅ خرید (LONG)";
            else if (shorts > longs && shorts >= 2) finalSignal = "🚨 فروش (SHORT)";

            // 🕒 افزودن زمان کنونی تهران
            TimeZoneInfo tz;
            try { tz = TimeZoneInfo.FindSystemTimeZoneById("Iran Standard Time"); }
            catch { tz = TimeZoneInfo.FindSystemTimeZoneById("Asia/Tehran"); }
            var nowTehran = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz);
            var currentTimeTehran = nowTehran.ToString("yyyy/MM/dd HH:mm");

            return Results.Ok(new { results, finalSignal, currentPrice = results.LastOrDefault()?.Entry ?? 0m, currentTimeTehran });
        });

        // 📌 اندپوینت لیست نمادها از دیتابیس (route ای که گفتی /api/currencies را استفاده می‌کنی)
        app.MapGet("/api/analysis/symbols", async (AppDbContext db) =>
        {
            var list = await db.Symbols
                .Where(s => s.IsActive)
                .OrderBy(s => s.DisplayName)
                .Select(s => new { symbol = s.SymbolCode, name = string.IsNullOrEmpty(s.DisplayName) ? s.SymbolCode : s.DisplayName })
                .ToListAsync();

            return Results.Ok(list);
        });

    }
}

public class AnalysisRequest
{
    public string Symbol { get; set; } = "";
    public List<string> Timeframes { get; set; } = new();
}
