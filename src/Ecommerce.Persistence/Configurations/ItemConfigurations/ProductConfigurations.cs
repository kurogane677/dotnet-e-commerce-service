using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ecommerce.Domain.Commons.Enums;
using Ecommerce.Domain.Entities.Product;

namespace Ecommerce.Persistence.Configurations.ItemConfigurations
{
    public class ProductConfigurations : IEntityTypeConfiguration<Products>
    {
        public void Configure(EntityTypeBuilder<Products> builder)
        {
            builder.ToTable("products", SchemaEnum.MASTER.ToString().ToLower());
            
            builder.Property(p => p.Price).HasColumnType("decimal(10,2)");
            
            builder.Property(p => p.Sku).IsRequired().HasMaxLength(50);
            builder.Property(p => p.IdempotencyActorId);
            builder.Property(p => p.IdempotencyKey).HasMaxLength(100);
            builder.Property(p => p.IdempotencyFingerprint).HasMaxLength(64);
            builder.HasIndex(p => p.Sku).IsUnique();
            builder.HasIndex(p => new { p.IdempotencyActorId, p.IdempotencyKey }).IsUnique();
            
            builder.HasOne(p => p.Category)
                .WithMany()
                .HasForeignKey(p => p.CategoryId)
                .OnDelete(DeleteBehavior.SetNull);

            // JSONB column
            builder.Property(p => p.AttributesJson)
                .HasColumnName("attributes")
                .HasColumnType("jsonb");

            // Generated, stored tsvector column - EF must never try to write to it
            builder.Property(p => p.SearchVector)
                .HasColumnName("search_vector")
                .HasComputedColumnSql(
                    "setweight(to_tsvector('english', coalesce(name, '')), 'A') || " +
                    "setweight(to_tsvector('english', coalesce(description, '')), 'B')",
                    stored: true);

            builder.HasIndex(p => p.SearchVector).HasMethod("GIN");
            builder.HasIndex(p => p.AttributesJson).HasMethod("GIN");

            builder.HasQueryFilter(p => p.DeletedAt == null);
        }
    }
}
