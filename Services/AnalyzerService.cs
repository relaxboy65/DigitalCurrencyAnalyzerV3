using DigitalCurrencyAnalyzerV3.Models;
using System.Globalization;

namespace DigitalCurrencyAnalyzerV3.Services;

public class AnalyzerService
{
    private readonly TwelveDataClient _client;
    private readonly TimeframeAnalyzer _timeframeAnalyzer = new();

    public TwelveDataClient Client => _client;
    public TimeframeAnalyzer TimeframeAnalyzer => _timeframeAnalyzer;

    public AnalyzerService(TwelveDataClient client) { _client = client; }

    public async Task<(List<AnalysisResult> results, string finalSignal, decimal currentPrice, string currentTimeTehran)>
        AnalyzeAsync(string symbol, List<string> timeframes)
    {
        var results = new List<AnalysisResult>();

        foreach (var tf in timeframes)
        {
            int outputSize = tf switch { "240min" => 1000, "720min" => 1000, _ => 300 };
            var data = await _client.GetHistoricAsync(symbol, tf, outputSize);
            // تضمین مرتب‌سازی صعودی
            data = data.OrderBy(c => c.Time).ToList();
            var result = _timeframeAnalyzer.AnalyzeSingleTimeframe(symbol, tf, data);
            results.Add(result);
        }

        // اکثریت
        string finalSignal = "🤔 بدون قطعیت (HOLD)";
        int longs = results.Count(r => r.Signal.Contains("LONG"));
        int shorts = results.Count(r => r.Signal.Contains("SHORT"));
        if (longs >= 2 && longs > shorts) finalSignal = "✅ خرید (LONG)";
        else if (shorts >= 2 && shorts > longs) finalSignal = "🚨 فروش (SHORT)";

        // انتخاب کوچک‌ترین تایم‌فریم برای قیمت لحظه‌ای
        string smallest = PickSmallest(timeframes);
        var latest = await _client.GetHistoricAsync(symbol, smallest, 2);
        // مرتب‌سازی و انتخاب جدیدترین
        var lastCandle = latest
            .OrderBy(c => c.Time)
            .LastOrDefault();

        decimal currentPrice = 0m;
        if (lastCandle != null) currentPrice = lastCandle.Close;
        else if (results.Count > 0) currentPrice = results.Last().Entry;

        string currentTimeTehran = "";
        if (lastCandle != null)
        {
            var utc = DateTime.SpecifyKind(lastCandle.Time, DateTimeKind.Utc);
            TimeZoneInfo tz;
            try { tz = TimeZoneInfo.FindSystemTimeZoneById(OperatingSystem.IsWindows() ? "Iran Standard Time" : "Asia/Tehran"); }
            catch { tz = TimeZoneInfo.FindSystemTimeZoneById("Asia/Tehran"); }
            var tehranTime = TimeZoneInfo.ConvertTimeFromUtc(utc, tz);
            currentTimeTehran = ToPersianDateTime(tehranTime); // با ثانیه و اعداد فارسی
        }

        return (results, finalSignal, currentPrice, currentTimeTehran);
    }

    private static string PickSmallest(List<string> tfs)
    {
        // نگاشت برای مقایسه اندازه
        int Rank(string tf) => tf switch
        {
            "5min" => 1,
            "15min" => 2,
            "30min" => 3,
            "60min" => 4,
            "240min" => 5,
            _ => 99
        };
        return tfs.OrderBy(Rank).FirstOrDefault() ?? "5min";
    }

    private static string ToPersianDateTime(DateTime tehranTime)
    {
        var pc = new PersianCalendar();
        int y = pc.GetYear(tehranTime);
        int m = pc.GetMonth(tehranTime);
        int d = pc.GetDayOfMonth(tehranTime);
        int hh = tehranTime.Hour;
        int mm = tehranTime.Minute;
        int ss = tehranTime.Second;

        string date = $"{y:0000}/{m:00}/{d:00}";
        string time = $"{hh:00}:{mm:00}:{ss:00}";
        return ToFa($"{date} {time}");
    }

    private static string ToFa(string s)
    {
        return s.Replace('0', '۰').Replace('1', '۱').Replace('2', '۲')
                .Replace('3', '۳').Replace('4', '۴').Replace('5', '۵')
                .Replace('6', '۶').Replace('7', '۷').Replace('8', '۸').Replace('9', '۹');
    }
}
