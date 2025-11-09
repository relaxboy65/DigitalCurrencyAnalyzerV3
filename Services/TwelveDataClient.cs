using DigitalCurrencyAnalyzerV3.Models;
using Microsoft.Extensions.Options;
using System.Net.Http.Json;
using System.Globalization;
using System.Text.Json.Serialization;

namespace DigitalCurrencyAnalyzerV3.Services;

public class TwelveDataClient
{
    private readonly HttpClient _http;
    private readonly ApiSettings _settings;

    public TwelveDataClient(HttpClient http, IOptions<ApiSettings> options)
    {
        _http = http;
        _settings = options.Value;
    }

    // متد کمکی برای جلوگیری از FormatException
    private static decimal SafeParse(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return 0m;
        if (decimal.TryParse(input, NumberStyles.Any, CultureInfo.InvariantCulture, out var result))
            return result;
        return 0m;
    }

    public async Task<List<Candle>> GetHistoricAsync(string symbol, string interval, int outputSize)
    {
        var url = $"{_settings.TwelveData.BaseUrl}/time_series?symbol={symbol}&interval={interval}&outputsize={outputSize}&apikey={_settings.TwelveData.ApiKey}";
        var response = await _http.GetFromJsonAsync<TwelveDataResponse>(url);

        if (response == null || response.Values == null)
            return new List<Candle>();

        return response.Values
            .Select(v => new Candle
            {
                Time = DateTime.TryParse(v.Datetime, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var dt) ? dt : DateTime.MinValue,
                Open = SafeParse(v.Open),
                High = SafeParse(v.High),
                Low = SafeParse(v.Low),
                Close = SafeParse(v.Close),
                Volume = SafeParse(v.Volume)
            })
            .Where(c => c.Time != DateTime.MinValue) // فقط داده‌های معتبر
            .OrderBy(c => c.Time)
            .ToList();
    }
}

public class TwelveDataResponse
{
    [JsonPropertyName("values")]
    public List<TwelveDataValue> Values { get; set; } = new();
}

public class TwelveDataValue
{
    [JsonPropertyName("datetime")]
    public string Datetime { get; set; } = "";

    [JsonPropertyName("open")]
    public string Open { get; set; } = "";

    [JsonPropertyName("high")]
    public string High { get; set; } = "";

    [JsonPropertyName("low")]
    public string Low { get; set; } = "";

    [JsonPropertyName("close")]
    public string Close { get; set; } = "";

    [JsonPropertyName("volume")]
    public string Volume { get; set; } = "";
}
