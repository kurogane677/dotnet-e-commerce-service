using WebApplication1.Domain.entities;

namespace WebApplication1.Domain.Entities.User
{
    public class OAuthAccounts : BaseEntity
    {
        public Guid UserId { get; set; }
        public Users User { get; set; } = null!;
        public string Provider { get; set; } = null!;
        public string ProviderUserId { get; set; } = null!;
        public string? AccessToken { get; set; }
        public string? RefreshToken { get; set; }
        public DateTime? TokenExpiresAt { get; set; }
    }
}
