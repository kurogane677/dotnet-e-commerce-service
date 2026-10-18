using Ecommerce.Domain.Commons.Enums;
using Ecommerce.Domain.Entities;

namespace Ecommerce.Domain.Entities.Transactions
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
