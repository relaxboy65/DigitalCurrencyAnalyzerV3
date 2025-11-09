using System.Text.Json.Serialization;

namespace DigitalCurrencyAnalyzerV3.Models;

public class AnalysisResult
{
    [JsonPropertyName("symbol")]
    public string Symbol { get; set; } = "";

    [JsonPropertyName("timeframe")]
    public string Timeframe { get; set; } = "";

    // سیگنال و نتیجه
    [JsonPropertyName("signal")]
    public string Signal { get; set; } = "";

    [JsonPropertyName("verdict")]
    public string Verdict { get; set; } = "";

    // قیمت‌ها و سطوح
    [JsonPropertyName("entry")]
    public decimal Entry { get; set; }

    [JsonPropertyName("sl")]
    public decimal SL { get; set; }

    [JsonPropertyName("tp1")]
    public decimal? TP1 { get; set; }

    [JsonPropertyName("tp2")]
    public decimal? TP2 { get; set; }

    // اندیکاتورها
    [JsonPropertyName("rsi")]
    public decimal RSI { get; set; }

    [JsonPropertyName("ema14")]
    public decimal EMA14 { get; set; }

    [JsonPropertyName("ema50")]
    public decimal EMA50 { get; set; }

    [JsonPropertyName("macd")]
    public decimal MACD { get; set; }

    [JsonPropertyName("macdSignal")]
    public decimal MACDSignal { get; set; }

    // مدیریت ریسک
    [JsonPropertyName("atr")]
    public decimal ATR { get; set; }

    [JsonPropertyName("riskPerUnit")]
    public decimal RiskPerUnit { get; set; }

    [JsonPropertyName("rrr")]
    public decimal RRR { get; set; }

    // هشدارها
    [JsonPropertyName("warnings")]
    public List<string> Warnings { get; set; } = new();
}
