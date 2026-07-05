using WebApplication1.Domain.Entities.User;

namespace WebApplication1.Domain.Entities.Authorization
{
    public class TokenBlackLists
    {
        public string Jti { get; set; } = null!;   // JWT 'jti' claim, primary key
        public Guid UserId { get; set; }
        public Users User { get; set; } = null!;
        public DateTime ExpiresAt { get; set; }
        public string? Reason { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
