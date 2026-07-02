namespace TTMaryWebAPI.Model
{

    public class SubVideoDto
    {
        public Guid Id { get; set; }
        public string Title { get; set; }
        public string FileName { get; set; }
        public string Url { get; set; }
    }

    public class VideoFileDto
    {
        public string Key { get; set; }
        public string FileName { get; set; }
        public string Url { get; set; }
        public long SizeBytes { get; set; }
        public DateTime LastModified { get; set; }
        public Guid? ItemId { get; set; }
        public string Type { get; set; }
        public decimal? Price { get; set; }
        public string Description { get; set; }
        public string Tags { get; set; }
        public string Category { get; set; }
        public string Title { get; set; }
        public string Visibility { get; set; }

        // 👇 new field
        public List<SubVideoDto> SubVideos { get; set; } = new();

        public DateTime? UploadedDate { get; set; }
    }
    
}
//(
//    string Key,            // videos/intro.mp4
//    string FileName,       // intro.mp4
//    string Url,            // https://rainbow-storage.sgp1.../videos/intro.mp4
//    long SizeBytes,
//    DateTime LastModified
//);

