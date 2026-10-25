using Ecommerce.Domain.Entities;
using Ecommerce.Domain.Entities.User;

namespace Ecommerce.Domain.Entities.Transactions;

public class MembershipPayments : BaseEntity
{
    public Guid UserId { get; set; }
    public Users User { get; set; } = null!;

    public Guid MembershipTierId { get; set; }
    public MembershipTiers MembershipTier { get; set; } = null!;

    public decimal Amount { get; set; }
    public string Method { get; set; } = "midtrans";
    public string Status { get; set; } = "PENDING";
    public string? TransactionRef { get; set; }
    public DateTime? PaidAt { get; set; }
}
