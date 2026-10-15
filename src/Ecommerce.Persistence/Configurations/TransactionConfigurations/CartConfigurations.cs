using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ecommerce.Domain.Commons.Enums;
using Ecommerce.Domain.Entities.Carts;

namespace Ecommerce.Persistence.Configurations.TransactionConfigurations
{
    public class CartConfigurations : IEntityTypeConfiguration<CartItems>
    {
        public void Configure(EntityTypeBuilder<CartItems> builder)
        {
            builder.ToTable("cart_items", SchemaEnum.TRANSACTION.ToString().ToLower());
            
            builder.HasIndex(c => new { c.UserId, c.ProductId }).IsUnique();
            
            builder.HasOne(c => c.User)
                .WithMany()
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(c => c.Product)
                .WithMany()
                .HasForeignKey(c => c.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
