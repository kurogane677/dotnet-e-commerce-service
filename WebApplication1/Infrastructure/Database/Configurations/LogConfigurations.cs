using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WebApplication1.Domain.Commons.Enums;
using WebApplication1.Domain.entities;
using WebApplication1.Domain.Entities;

namespace WebApplication1.Infrastructure.Database.Configurations
{
    public class LogConfigurations : IEntityTypeConfiguration<AuditLogs>
    {
        public void Configure(EntityTypeBuilder<AuditLogs> builder)
        {
            builder.ToTable("audit_log", SchemaEnum.PUBLIC.ToString().ToLower());

            builder.Property(a => a.OldDataJson)
                .HasColumnName("old_data")
                .HasColumnType("jsonb");
            builder.Property(a => a.NewDataJson)
                .HasColumnName("new_data")
                .HasColumnType("jsonb");
            
            builder.HasIndex(a => new { a.TableName, a.RecordId });

            builder.Property(a => a.ChangedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            builder.ToTable(t => t.HasTrigger("trg_audit_users")); // marks table as trigger-affected so EF Core 8+ uses safer save behavior
        }
    }
}
