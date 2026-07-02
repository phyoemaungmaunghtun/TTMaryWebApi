namespace TTMaryWebAPI.Model
{
    public class PdfListItemVm
    {
        public string Key { get; set; }
        public string FileName { get; set; }
        public string Url { get; set; }

        public Guid? ItemId { get; set; }
        public string Title { get; set; }
        public string Author { get; set; }
        public string Publisher { get; set; }
        public DateTime? PublicationDate { get; set; }
        public decimal? Amount { get; set; }

        public string? PreviewPath { get; set; }


    }

}

