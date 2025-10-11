namespace TTMaryWebAPI.Model
{
    public class TopupRequestDto
    {
        public string userId { get; set; }
        public string uploadedImageBase64 { get; set; }
       // public decimal Amount { get; set; }
       // public string PaymentId { get; set; } // Optional
    }
}
