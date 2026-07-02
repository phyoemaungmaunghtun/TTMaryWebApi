namespace TTMaryWebAPI.Model
{
    public class AppVersion
    {
        public Guid Id { get; set; }
        public string Version { get; set; }
        public string AppLink { get; set; }
        public string FileName { get; set; }
        public string Path { get; set; }
        public DateTime CreatedOn { get; set; }
        public DateTime? ModifiedOn { get; set; }
    }
}
