using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WebApplication1.Domain.Commons.Enums;
using WebApplication1.Domain.Entities.User;

namespace WebApplication1.Infrastructure.Database.Configurations.AuthConfigurations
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
