using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WebApplication1.Domain.Commons.Enums;
using WebApplication1.Domain.Entities.Product;

namespace WebApplication1.Infrastructure.Database.Configurations.ItemConfigurations
{
    public class ProductConfigurations : IEntityTypeConfiguration<Products>
    {
        public void Configure(EntityTypeBuilder<Products> builder)
        {
            builder.ToTable("products", SchemaEnum.MASTER.ToString().ToLower());
            
            builder.Property(p => p.Price).HasColumnType("decimal(10,2)");
            
            builder.HasIndex(p => p.Sku).IsUnique();
            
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
