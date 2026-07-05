using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WebApplication1.Domain.Commons.Enums;
using WebApplication1.Domain.Entities.Authorization;

namespace WebApplication1.Infrastructure.Database.Configurations.AuthConfigurations
{
    public class TokenBlacklistConfigurations : IEntityTypeConfiguration<TokenBlackLists>
    {
        public void Configure(EntityTypeBuilder<TokenBlackLists> builder)
        {
            builder.ToTable("token_blacklists", SchemaEnum.MASTER.ToString().ToLower());
            
            builder.HasKey(t => t.Jti);
            
            builder.HasOne(t => t.User)
                .WithMany()
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
