using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ecommerce.Domain.Commons.Enums;
using Ecommerce.Domain.Entities.Product;

namespace Ecommerce.Persistence.Configurations.ItemConfigurations
{
    public class CategoryConfigurations : IEntityTypeConfiguration<Categories>
    {
        public void Configure(EntityTypeBuilder<Categories> builder)
        {
            builder.ToTable("categories", SchemaEnum.MASTER.ToString().ToLower());
            
            builder.HasIndex(c => c.Name)
                .IsUnique();
            
            builder.HasOne(c => c.Parent)
                .WithMany()
                .HasForeignKey(c => c.ParentId)
                .OnDelete(DeleteBehavior.Restrict);
            
            builder.HasQueryFilter(c => c.DeletedAt == null);
        }
    }
}
