using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WebApplication1.Domain.Commons.Enums;
using WebApplication1.Domain.Entities.Transactions;

namespace WebApplication1.Infrastructure.Database.Configurations.TransactionConfigurations
{
    public class OrderConfigurations : IEntityTypeConfiguration<Orders>
    {
        public void Configure(EntityTypeBuilder<Orders> builder)
        {
            builder.ToTable("orders", SchemaEnum.TRANSACTION.ToString().ToLower());
            
            builder.Property(o => o.TotalAmount)
                .HasColumnType("decimal(10,2)");
            
            builder.HasOne(o => o.User)
                .WithMany(u => u.Orders)
                .HasForeignKey(o => o.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            
            builder.HasOne(o => o.ShippingAddress)
                .WithMany()
                .HasForeignKey(o => o.ShippingAddressId)
                .OnDelete(DeleteBehavior.SetNull);
        }
    }
}
