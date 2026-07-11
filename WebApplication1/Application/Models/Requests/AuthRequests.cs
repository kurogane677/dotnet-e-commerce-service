namespace WebApplication1.Application.Models.Requests
{
    public class AuthRequests
    {
    }

    public class RegisterRequest : AuthRequests
    {
        public string fullName { get; set; } = "";
        public string username { get; set; } = "";
        public string email { get; set; } = "";
        public string password { get; set; } = "";
    }

    public class LoginRequest : AuthRequests
    {
        public string email { get; set; } = "";
        public string password { get; set; } = "";
    }
}
