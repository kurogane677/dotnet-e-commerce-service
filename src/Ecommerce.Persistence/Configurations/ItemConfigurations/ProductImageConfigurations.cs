using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ecommerce.Domain.Commons.Enums;
using Ecommerce.Domain.Entities.Product;

namespace Ecommerce.Persistence.Configurations.ItemConfigurations
{
    public class ProductImageConfigurations : IEntityTypeConfiguration<ProductImages>
    {
        public void Configure(EntityTypeBuilder<ProductImages> builder)
        {
            builder.ToTable("product_images", SchemaEnum.MASTER.ToString().ToLower());
            
            builder.Property(pi => pi.Url).IsRequired();
            builder.Property(pi => pi.SortOrder).HasDefaultValue(0);
            builder.Property(pi => pi.IsPrimary).HasDefaultValue(false);
            builder.Property(pi => pi.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            builder.HasIndex(pi => new { pi.ProductId, pi.SortOrder }).IsUnique();

            builder.HasOne(pi => pi.Product)
                .WithMany(p => p.Images)
                .HasForeignKey(pi => pi.ProductId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
