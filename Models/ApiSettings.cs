namespace DigitalCurrencyAnalyzerV3.Models;

public class ApiSettings
{
    public ApiProviderSettings CryptoCompare { get; set; } = new();
    public ApiProviderSettings TwelveData { get; set; } = new();
}

public class ApiProviderSettings
{
    public string BaseUrl { get; set; } = "";
    public string ApiKey { get; set; } = ""; // برای CryptoCompare خالی می‌مونه
}
