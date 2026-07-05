using WebApplication1.Domain.Commons.Enums;
using WebApplication1.Domain.entities;

namespace WebApplication1.Domain.Entities.Transactions
{
    public class Payments : BaseEntity
    {
        public Guid OrderId { get; set; }
        public Orders Order { get; set; } = null!;
        public string Method { get; set; } = null!;
        public decimal Amount { get; set; }
        public string Status { get; set; } = STATUS.PENDING.ToString();
        public string? TransactionRef { get; set; }
        public DateTime? PaidAt { get; set; }
    }
}
