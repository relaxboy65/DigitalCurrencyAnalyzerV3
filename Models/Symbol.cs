namespace DigitalCurrencyAnalyzerV3.Models;

public class Symbol
{
    public int Id { get; set; }
    public string SymbolCode { get; set; } = "";   // مثال: XAU/USD یا BTCUSD
    public string? DisplayName { get; set; }

    // موجود بودن در API رایگان
    public bool IsFreeApiAvailable { get; set; } = false;

    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? UpdatedAt { get; set; }
}
