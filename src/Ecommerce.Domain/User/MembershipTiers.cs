using Ecommerce.Domain.Entities;
namespace Ecommerce.Domain.Entities.User;
public class MembershipTiers : BaseEntity
{
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public int Rank { get; set; }
    public decimal MonthlyPrice { get; set; }
    public string? BenefitsJson { get; set; }
    public bool IsActive { get; set; } = true;
    public ICollection<UserMemberships> UserMemberships { get; set; } = new List<UserMemberships>();
}
