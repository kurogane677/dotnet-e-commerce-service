using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WebApplication1.Domain.Commons.Enums;
using WebApplication1.Domain.Entities.User;

namespace WebApplication1.Infrastructure.Database.Configurations.AuthConfigurations
{
    public class OAuthConfigurations : IEntityTypeConfiguration<OAuthAccounts>
    {
        public void Configure(EntityTypeBuilder<OAuthAccounts> builder)
        {
            builder.ToTable("oauth_accounts", SchemaEnum.MASTER.ToString().ToLower());
            
            builder.HasIndex(o => new { o.Provider, o.ProviderUserId })
                .IsUnique();

            builder.HasOne(o => o.User)
                    .WithMany(u => u.OAuthAccounts)
                    .HasForeignKey(o => o.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
