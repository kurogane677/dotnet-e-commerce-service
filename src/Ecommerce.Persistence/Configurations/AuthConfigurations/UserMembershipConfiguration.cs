using Ecommerce.Domain.Commons.Enums;
using Ecommerce.Domain.Entities.User;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace Ecommerce.Persistence.Configurations.AuthConfigurations;
public sealed class UserMembershipConfiguration : IEntityTypeConfiguration<UserMemberships>
{
    public void Configure(EntityTypeBuilder<UserMemberships> builder)
    {
        builder.ToTable("user_memberships", SchemaEnum.MASTER.ToString().ToLower());
        builder.HasIndex(x => new { x.UserId, x.Status });
        builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.MembershipTier).WithMany(x => x.UserMemberships).HasForeignKey(x => x.MembershipTierId).OnDelete(DeleteBehavior.Restrict);
    }
}
