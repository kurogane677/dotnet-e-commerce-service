using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ecommerce.Domain.Commons.Enums;
using Ecommerce.Domain.Entities.Transactions;

namespace Ecommerce.Persistence.Configurations.TransactionConfigurations
{
    public class PaymentConfigurations : IEntityTypeConfiguration<Payments>
    {
        public void Configure(EntityTypeBuilder<Payments> builder)
        {
            builder.ToTable("payments", SchemaEnum.TRANSACTION.ToString().ToLower());
            
            builder.Property(p => p.Amount)
                .HasColumnType("decimal(10,2)");
            
            builder.HasOne(p => p.Order)
                .WithMany(o => o.Payments)
                .HasForeignKey(p => p.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
