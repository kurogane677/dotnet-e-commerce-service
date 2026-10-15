using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ecommerce.Domain.Commons.Enums;
using Ecommerce.Domain.Entities.User;

namespace Ecommerce.Persistence.Configurations.AuthConfigurations
{
    public class UserConfiguration : IEntityTypeConfiguration<Users>
    {
        public void Configure(EntityTypeBuilder<Users> builder)
        {
            builder.ToTable("users", SchemaEnum.MASTER.ToString().ToLower());

            builder.Property(u => u.Username).HasMaxLength(15);
            builder.Property(u => u.Email).HasMaxLength(150);

            builder.HasIndex(u => u.Username).IsUnique();
            builder.HasIndex(u => u.Email).IsUnique();

            builder.HasQueryFilter(u => u.DeletedAt == null);
        }

    }
}
