using Ecommerce.Domain.Entities;
namespace Ecommerce.Domain.Entities.User;
public class UserMemberships : BaseEntity
{
    public Guid UserId { get; set; }
    public Users User { get; set; } = null!;
    public Guid MembershipTierId { get; set; }
    public MembershipTiers MembershipTier { get; set; } = null!;
    public string Status { get; set; } = "ACTIVE";
    public DateTime StartedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public DateTime? SuspendedAt { get; set; }
}
