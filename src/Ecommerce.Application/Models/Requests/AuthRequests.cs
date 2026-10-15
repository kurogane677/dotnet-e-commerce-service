namespace Ecommerce.Application.Models.Requests;

public class RegisterRequest
{
    public string fullName { get; set; } = "";
    public string username { get; set; } = "";
    public string email { get; set; } = "";
    public string password { get; set; } = "";
}

public class LoginRequest
{
    public string email { get; set; } = "";
    public string password { get; set; } = "";
}
