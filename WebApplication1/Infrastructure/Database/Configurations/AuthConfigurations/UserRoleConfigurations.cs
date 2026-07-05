using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WebApplication1.Domain.Commons.Enums;
using WebApplication1.Domain.Entities.User;

namespace WebApplication1.Infrastructure.Database.Configurations.AuthConfigurations
{
    public class UserRoleConfigurations : IEntityTypeConfiguration<UserRoles>
    {
        public void Configure(EntityTypeBuilder<UserRoles> builder)
        {
            builder.ToTable("user_roles", SchemaEnum.MASTER.ToString().ToLower());
            
            builder.HasKey(ur => new { ur.UserId, ur.RoleId });
            
            builder.HasOne(ur => ur.User)
                .WithMany(u => u.UserRoles)
                .HasForeignKey(ur => ur.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(ur => ur.Role)
                .WithMany(r => r.UserRoles)
                .HasForeignKey(ur => ur.RoleId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasIndex(ur => ur.RoleId);

            builder.Property(ur => ur.AssignedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        }
    }
}
