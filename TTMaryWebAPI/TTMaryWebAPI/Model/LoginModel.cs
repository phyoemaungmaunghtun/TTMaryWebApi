namespace TTMaryWebAPI.Model
{
    public class LoginModel
    {
       
    }

    // Models/LoginRequest.cs
    public class LoginRequest
    {
        public string Email { get; set; }
    }

    // Models/LoginResponse.cs
    public class LoginResponse
    {
        public bool IsRegister { get; set; } // "Y" or "N"
        public string UserName { get; set; }
        public Guid UserID { get; set; }
        public bool IsSubScriber { get; set; } // "Y" or "N"
    }
}
