using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System.Data;
using WebApplication1.Domain.Commons.Enums;
using WebApplication1.Domain.Entities.User;

namespace WebApplication1.Infrastructure.Database.Configurations.AuthConfigurations
{
    public class RoleConfigurations : IEntityTypeConfiguration<Roles>
    {
        public void Configure(EntityTypeBuilder<Roles> builder)
        {
            builder.ToTable("roles", SchemaEnum.MASTER.ToString().ToLower());
            
            builder.HasIndex(r => r.Name)
                .IsUnique();

            builder.HasData(
                new Roles { Id = Guid.Parse("bd5a3555-c8c2-4a05-b0a8-47a63d0d0950"), Name = RoleEnum.CUSTOMER.ToString(), Description = "Can browse, purchase, and review products", CreatedAt = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), CreatedBy = "SYSTEM" },
                new Roles { Id = Guid.Parse("1415b8ab-e143-4b8c-8462-51c6b1350ecd"), Name = RoleEnum.SELLER.ToString(), Description = "Can manage own product listings and orders", CreatedAt = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), CreatedBy = "SYSTEM" },
                new Roles { Id = Guid.Parse("9ed82d5b-afc4-4e32-a6b1-f1ef49adeb8c"), Name = RoleEnum.ADMIN.ToString(), Description = "Full access to manage the platform", CreatedAt = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), CreatedBy = "SYSTEM" }
            );
        }
    }
}
