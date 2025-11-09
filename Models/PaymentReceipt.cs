namespace DigitalCurrencyAnalyzerV3.Models
{
    public class PaymentReceipt
    {
        public int Id { get; set; }
        public string Username { get; set; } = "";
        public string FilePath { get; set; } = "";
        public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
        public bool IsReviewed { get; set; } = false;
        public string? AdminNote { get; set; }
        public string Status { get; set; } = "Pending";
        public int? DaysAdded { get; set; }   
    }
}
