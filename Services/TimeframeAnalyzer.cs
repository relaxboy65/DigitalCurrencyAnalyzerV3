using DigitalCurrencyAnalyzerV3.Models;

namespace DigitalCurrencyAnalyzerV3.Services;

public class TimeframeAnalyzer
{
    private static string? lastSignal = null;

    public AnalysisResult AnalyzeSingleTimeframe(string symbol, string tf, List<Candle> candles)
    {
        var res = new AnalysisResult
        {
            Symbol = symbol.ToUpper(),
            Timeframe = tf,
            Signal = "🤝 HOLD",
            Verdict = "🤝 خنثی"
        };

        if (candles == null || candles.Count < 50)
        {
            res.Signal = "⚠️ داده کافی نیست";
            return res;
        }

        var closes = candles.Select(c => c.Close).ToList();
        var rsiList = IndicatorService.CalculateRSI(closes, 14);
        var ema14List = IndicatorService.CalculateEMA(closes, 14);
        var ema50List = IndicatorService.CalculateEMA(closes, 50);
        var macdTuple = IndicatorService.CalculateMACD(closes);

        if (!rsiList.Any() || !ema14List.Any() || !ema50List.Any() || !macdTuple.macd.Any() || !macdTuple.signal.Any())
        {
            res.Signal = "⚠️ داده کافی نیست";
            return res;
        }

        decimal rsi = rsiList.Last();
        decimal ema14 = ema14List.Last();
        decimal ema50 = ema50List.Last();
        decimal macd = macdTuple.macd.Last();
        decimal macdSignal = macdTuple.signal.Last();

        res.RSI = rsi;
        res.EMA14 = ema14;
        res.EMA50 = ema50;
        res.MACD = macd;
        res.MACDSignal = macdSignal;

        int score = IndicatorService.ScoreConfluence(rsi, ema14, ema50, macd, macdSignal);
        res.Signal = score >= 2 ? "📈 LONG" : (score <= -2 ? "📉 SHORT" : "🤝 HOLD");

        decimal atr = IndicatorService.CalculateATR(candles);
        res.ATR = atr;
        decimal price = closes.Last();
        res.Entry = price;

        bool isLong = res.Signal.Contains("LONG");
        bool isShort = res.Signal.Contains("SHORT");

        if (isLong)
        {
            res.SL = price - atr;
            res.TP1 = price + atr * 2;
            res.TP2 = price + atr * 3;
        }
        else if (isShort)
        {
            res.SL = price + atr;
            res.TP1 = price - atr * 2;
            res.TP2 = price - atr * 3;
        }
        else
        {
            // ✅ وقتی HOLD است: فقط سطوح را صفر کن، هشدارها را پاک نکن
            res.SL = 0;
            res.TP1 = 0;
            res.TP2 = 0;
        }

        if (lastSignal == res.Signal && (isLong || isShort))
            res.Warnings.Add("سیگنال تکراری صادر شد، اما TP/SL دوباره محاسبه شد.");
        lastSignal = res.Signal;

        res.RiskPerUnit = res.SL == 0 ? 0 : Math.Abs(res.Entry - res.SL);
        var reward1 = res.TP1 == 0 ? 0 : Math.Abs(res.TP1 ?? 0m - res.Entry);
        res.RRR = res.RiskPerUnit > 0 ? reward1 / res.RiskPerUnit : 0;

        // هشدارها فقط وقتی LONG یا SHORT هستند اضافه می‌شوند
        if (isLong || isShort)
            res.Warnings.AddRange(BuildWarnings(res.Signal, rsi, ema50, atr, res.Entry, res.SL, res.TP1 ?? 0m));

        bool hasCritical = res.Warnings.Any(w => w.Contains("اشباع") || w.Contains("SL") || w.Contains("R/R"));
        if (isLong)
            res.Verdict = hasCritical ? "⛔ اسکپ (ورود نکن)" : "✅ ورود LONG";
        else if (isShort)
            res.Verdict = hasCritical ? "⛔ اسکپ (ورود نکن)" : "✅ ورود SHORT";

        return res;
    }

    private static List<string> BuildWarnings(string finalSignal, decimal rsi, decimal ema50, decimal atr, decimal entry, decimal sl, decimal tp1)
    {
        var warnings = new List<string>();
        bool isLong = finalSignal.Contains("LONG");
        bool isShort = finalSignal.Contains("SHORT");

        decimal risk = Math.Abs(entry - sl);
        decimal reward = Math.Abs(tp1 - entry);
        decimal rrr = risk > 0 ? reward / risk : 0;

        if (isLong && rsi >= 65) warnings.Add("RSI نزدیک اشباع خرید است → احتمال اصلاح کوتاه‌مدت.");
        if (isShort && rsi <= 35) warnings.Add("RSI نزدیک اشباع فروش است → احتمال اصلاح کوتاه‌مدت.");

        if (isLong && sl > ema50) warnings.Add("SL بهتر است زیر EMA50 باشد.");
        if (isShort && sl < ema50) warnings.Add("SL بهتر است بالای EMA50 باشد.");

        if (risk < atr * 0.8m) warnings.Add("فاصله SL کمتر از 0.8×ATR است → احتمال خوردن SL زیاد.");
        if (rrr < 1.8m) warnings.Add($"نسبت R/R پایین است ({rrr:N2}).");

        return warnings;
    }
}
