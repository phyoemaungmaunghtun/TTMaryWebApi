namespace TTMaryWebAPI.Model
{
    public class PurchaseRequestDto
    {

        public string ItemId { get; set; }
        public decimal Amount { get; set; }
        public string UserId { get; set; }
        public string PromoCode { get; set; } // Optional
    }
}
