using System.Net;
using WebApplication1.Domain.Entities.User;

namespace WebApplication1.Domain.Entities.Authorization
{
    public class RefreshTokens
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public Users User { get; set; } = null!;
        public string TokenHash { get; set; } = null!;   // SHA-256 hash, never the raw token
        public string? DeviceName { get; set; }
        public IPAddress? IpAddress { get; set; }
        public string? UserAgent { get; set; }
        public DateTime IssuedAt { get; set; } = DateTime.UtcNow;
        public DateTime ExpiresAt { get; set; }
        public DateTime? RevokedAt { get; set; }
        public Guid? ReplacedById { get; set; }
        public RefreshTokens? ReplacedBy { get; set; }
        public DateTime? LastUsedAt { get; set; }
    }
}
