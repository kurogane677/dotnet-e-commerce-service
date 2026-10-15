using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ecommerce.Domain.Commons.Enums;
using Ecommerce.Domain.Entities.User;

namespace Ecommerce.Persistence.Configurations.AuthConfigurations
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
