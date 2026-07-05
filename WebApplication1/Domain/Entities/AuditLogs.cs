namespace WebApplication1.Domain.Entities
{
    public class AuditLogs
    {
        public long Id { get; set; }
        public string TableName { get; set; } = null!;
        public Guid RecordId { get; set; }
        public string Action { get; set; } = null!;
        public string? OldDataJson { get; set; }
        public string? NewDataJson { get; set; }
        public Guid? ChangedBy { get; set; }
        public DateTime ChangedAt { get; set; }
    }
}
