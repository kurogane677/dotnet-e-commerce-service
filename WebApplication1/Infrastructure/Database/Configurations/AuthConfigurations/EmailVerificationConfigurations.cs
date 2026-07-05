using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WebApplication1.Domain.Commons.Enums;
using WebApplication1.Domain.Entities.User;

namespace WebApplication1.Infrastructure.Database.Configurations.AuthConfigurations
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
