namespace TTMaryWebAPI.Model
{
    public class UpdateUserProfileDto
    {
        public string? UserName { get; set; }
        public DateTime? DOB { get; set; }
        public string? Gender { get; set; }
        public string? UserProfile { get; set; } // profile image URL or base64 string
      //  public string? ModifiedBy { get; set; }
    }
}
