using WebApplication1.Domain.entities;

namespace WebApplication1.Domain.Entities.User
{
    public class EmailVerificationTokens : BaseEntity
    {
        public Guid UserId { get; set; }
        public Users User { get; set; } = null!;
        public string Token { get; set; } = null!;
        public DateTime ExpiresAt { get; set; }
        public DateTime? UsedAt { get; set; }
    }
}
