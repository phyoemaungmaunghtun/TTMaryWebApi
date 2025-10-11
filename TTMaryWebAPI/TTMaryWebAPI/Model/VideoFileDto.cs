namespace TTMaryWebAPI.Model
{

    public class VideoFileDto
    {
        public string Key { get; set; }
        public string FileName { get; set; }
        public string Url { get; set; }
        public long SizeBytes { get; set; }

        public DateTime LastModified { get; set; }

        // From database
        public Guid? ItemId { get; set; }
        public string? Type { get; set; }
        public decimal? Price { get; set; }

        // new columns
        public string? Title { get; set; }
        public string? Description { get; set; }
        public string? Category { get; set; }
        public string? Visibility { get; set; }
        public string? Tags { get; set; }

        // public PageInfo PageInfo{ get; set; }

        // public decimal? CashBalance { get; set; }
    }
}
//(
//    string Key,            // videos/intro.mp4
//    string FileName,       // intro.mp4
//    string Url,            // https://rainbow-storage.sgp1.../videos/intro.mp4
//    long SizeBytes,
//    DateTime LastModified
//);

