using Microsoft.EntityFrameworkCore;
using WebApplication1.Domain.entities;

namespace WebApplication1.Infrastructure.Persistances
{
    public static class AuditExtensions
    {
        public static void ConfigureAudit(this ModelBuilder builder)
        {

            foreach (var entity in builder.Model
                .GetEntityTypes()
                .Where(x => typeof(BaseEntity).IsAssignableFrom(x.ClrType)))
            {

                builder.Entity(entity.ClrType)
                    .Property(nameof(BaseEntity.Id))
                    .HasDefaultValueSql("gen_random_uuid()");

                builder.Entity(entity.ClrType)
                    .Property(nameof(BaseEntity.CreatedAt))
                    .HasDefaultValueSql("CURRENT_TIMESTAMP");
            }

        }

    }
}
