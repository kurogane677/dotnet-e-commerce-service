using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WebApplication1.Domain.Commons.Enums;
using WebApplication1.Domain.Entities.Product;

namespace WebApplication1.Infrastructure.Database.Configurations.ItemConfigurations
{
    public class CategoryConfigurations : IEntityTypeConfiguration<Categories>
    {
        public void Configure(EntityTypeBuilder<Categories> builder)
        {
            builder.ToTable("categories", SchemaEnum.MASTER.ToString().ToLower());
            
            builder.HasOne(c => c.Parent)
                .WithMany()
                .HasForeignKey(c => c.ParentId)
                .OnDelete(DeleteBehavior.Restrict);
            
            builder.HasQueryFilter(c => c.DeletedAt == null);
        }
    }
}
