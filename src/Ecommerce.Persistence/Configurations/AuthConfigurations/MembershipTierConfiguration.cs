using Ecommerce.Domain.Commons.Enums;
using Ecommerce.Domain.Entities.User;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace Ecommerce.Persistence.Configurations.AuthConfigurations;
public sealed class MembershipTierConfiguration : IEntityTypeConfiguration<MembershipTiers>
{
    public void Configure(EntityTypeBuilder<MembershipTiers> builder)
    {
        builder.ToTable("membership_tiers", SchemaEnum.MASTER.ToString().ToLower());
        builder.HasIndex(x => x.Name).IsUnique();
        builder.Property(x => x.MonthlyPrice).HasColumnType("decimal(10,2)");
        builder.HasData(
            new MembershipTiers { Id = Guid.Parse("f0c8a0a0-0a00-4a00-8a00-000000000000"), Name = "BRONZE", Description = "Free membership", Rank = 1, MonthlyPrice = 0, BenefitsJson = "{\"discountPercent\":0}", IsActive = true, CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), CreatedBy = "SYSTEM" },
            new MembershipTiers { Id = Guid.Parse("f1c8a1a1-1a11-4a11-8a11-111111111111"), Name = "SILVER", Description = "Entry membership", Rank = 2, MonthlyPrice = 10_000m, BenefitsJson = "{\"discountPercent\":0}", IsActive = true, CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), CreatedBy = "SYSTEM" },
            new MembershipTiers { Id = Guid.Parse("f2c8a2a2-2a22-4a22-8a22-222222222222"), Name = "GOLD", Description = "Gold membership", Rank = 3, MonthlyPrice = 25_000m, BenefitsJson = "{\"discountPercent\":5}", IsActive = true, CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), CreatedBy = "SYSTEM" },
            new MembershipTiers { Id = Guid.Parse("f3c8a3a3-3a33-4a33-8a33-333333333333"), Name = "PLATINUM", Description = "Premium membership", Rank = 4, MonthlyPrice = 50_000m, BenefitsJson = "{\"discountPercent\":10}", IsActive = true, CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), CreatedBy = "SYSTEM" });
    }
}
