namespace TTMaryWebAPI.Model
{
    public class RegisterModel
    {
    }

    // Models/RegisterRequest.cs
    public class RegisterRequest
    {
        public string Email { get; set; }
        public string UserName { get; set; }
        public string DOB { get; set; } // Accepting DOB as string (e.g., "1990-01-01")
        public string Gender { get; set; }
    }

    // Models/RegisterResponse.cs
    public class RegisterResponse
    {
        public int StatusCode { get; set; }
        public string Status { get; set; }
        public Guid UserID { get; set; }
    }

}
