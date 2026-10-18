using System.ComponentModel.DataAnnotations;

namespace Ecommerce.Application.Models.Requests;

public class RegisterRequest
{
    [Required, MinLength(2)]
    public string fullName { get; set; } = "";
    [Required, MinLength(3)]
    public string username { get; set; } = "";
    [Required, EmailAddress]
    public string email { get; set; } = "";
    [Required, MinLength(8)]
    public string password { get; set; } = "";
}

public class LoginRequest
{
    public string email { get; set; } = "";
    public string password { get; set; } = "";
}
