using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ecommerce.Domain.Commons.Enums;
using Ecommerce.Domain.Entities.Product;

namespace Ecommerce.Persistence.Configurations.ItemConfigurations
{
    public class ProductReviewConfigurations : IEntityTypeConfiguration<ProductReviews>
    {
        public void Configure(EntityTypeBuilder<ProductReviews> builder)
        {
            builder.ToTable("product_reviews", SchemaEnum.MASTER.ToString().ToLower());

            builder.HasOne(r => r.Product)
                .WithMany(p => p.Reviews)
                .HasForeignKey(r => r.ProductId)
                .OnDelete(DeleteBehavior.Cascade);
            builder.HasOne(r => r.User)
                .WithMany()
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            
            builder.HasQueryFilter(r => r.DeletedAt == null);
        }
    }
}
