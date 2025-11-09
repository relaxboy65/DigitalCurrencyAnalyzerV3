namespace DigitalCurrencyAnalyzerV3.Models
{
    public class Subscription
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string Type { get; set; } = string.Empty;
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int Days { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string Source { get; set; } = "admin"; // "receipt" یا "admin"
        public int? ReceiptId { get; set; }
        public PaymentReceipt? Receipt { get; set; }

        // Navigation property
        public User User { get; set; }
    }
}
