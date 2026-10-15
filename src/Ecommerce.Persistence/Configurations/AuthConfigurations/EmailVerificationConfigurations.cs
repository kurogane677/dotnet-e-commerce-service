using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ecommerce.Domain.Commons.Enums;
using Ecommerce.Domain.Entities.User;

namespace Ecommerce.Persistence.Configurations.AuthConfigurations
{
    public class EmailVerificationConfigurations : IEntityTypeConfiguration<EmailVerificationTokens>
    {
        public void Configure(EntityTypeBuilder<EmailVerificationTokens> builder)
        {
            builder.ToTable("email_verification_tokens", SchemaEnum.MASTER.ToString().ToLower());

            builder.HasIndex(t => t.Token).IsUnique();
            
            builder.HasOne(t => t.User)
                .WithMany()
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
