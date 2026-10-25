using Ecommerce.Domain.Commons.Enums;
using Ecommerce.Domain.Entities.Transactions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ecommerce.Persistence.Configurations.TransactionConfigurations;

public sealed class MembershipPaymentConfigurations : IEntityTypeConfiguration<MembershipPayments>
{
    public void Configure(EntityTypeBuilder<MembershipPayments> builder)
    {
        builder.ToTable("membership_payments", SchemaEnum.TRANSACTION.ToString().ToLower());

        builder.Property(p => p.Amount)
            .HasColumnType("decimal(10,2)");

        builder.HasOne(p => p.User)
            .WithMany()
            .HasForeignKey(p => p.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(p => p.MembershipTier)
            .WithMany()
            .HasForeignKey(p => p.MembershipTierId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(p => p.UserId);
        builder.HasIndex(p => p.Status);
    }
}
