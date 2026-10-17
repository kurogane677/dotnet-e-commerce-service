using System.ComponentModel.DataAnnotations;
namespace Ecommerce.Application.Membership;
public sealed record MembershipResponse(Guid Id, string TierName, int Rank, string Status, DateTime StartedAt, DateTime? ExpiresAt, string? BenefitsJson);
public sealed record ActivateMembershipRequest([Required] Guid TierId);
