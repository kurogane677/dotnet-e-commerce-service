using WebApplication1.Domain.entities;
using WebApplication1.Domain.Entities.Authorization;
using WebApplication1.Domain.Entities.Transactions;

namespace WebApplication1.Domain.Entities.User
{
    public class Users : BaseEntity
    {
        public string FullName { get; set; } = "";
        public string Username { get; set; } = "";
        public string Email { get; set; } = "";
        public string Password { get; set; } = "";
        public string? AvatarUrl { get; set; }
        public bool EmailVerified { get; set; } = false;
        public DateTime? EmailVerifiedAt { get; set; }
        public DateTime? DeletedAt { get; set; }
        public ICollection<OAuthAccounts> OAuthAccounts { get; set; } = new List<OAuthAccounts>();
        public ICollection<RefreshTokens> RefreshTokens { get; set; } = new List<RefreshTokens>();
        public ICollection<UserRoles> UserRoles { get; set; } = new List<UserRoles>();
        public ICollection<Addresses> Addresses { get; set; } = new List<Addresses>();
        public ICollection<Orders> Orders { get; set; } = new List<Orders>();
    }
}
