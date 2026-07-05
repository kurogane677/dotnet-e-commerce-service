using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WebApplication1.Domain.Commons.Enums;
using WebApplication1.Domain.Entities.Authorization;

namespace WebApplication1.Infrastructure.Database.Configurations.AuthConfigurations
{
    public class RefreshTokenConfigurations : IEntityTypeConfiguration<RefreshTokens>
    {
        public void Configure(EntityTypeBuilder<RefreshTokens> builder)
        {
            builder.ToTable("refresh_tokens", SchemaEnum.MASTER.ToString().ToLower());

            builder.Property(r => r.Id).HasDefaultValueSql("gen_random_uuid()");

            builder.HasIndex(r => r.TokenHash)
                .IsUnique();
            builder.HasIndex(r => r.UserId)
                .HasFilter("revoked_at IS NULL");
            
            builder.HasOne(r => r.User)
                .WithMany(u => u.RefreshTokens)
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            builder.HasOne(r => r.ReplacedBy)
                .WithMany()
                .HasForeignKey(r => r.ReplacedById)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
