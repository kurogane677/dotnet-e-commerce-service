using Ecommerce.Domain.Commons.Enums;
using Ecommerce.Domain.Entities;
using Ecommerce.Domain.Entities.User;

namespace Ecommerce.Domain.Entities.Transactions
{
    public class Orders : BaseEntity
    {
        public Guid UserId { get; set; }
        public Users User { get; set; } = null!;
        public Guid? ShippingAddressId { get; set; }
        public Addresses? ShippingAddress { get; set; }
        public string Status { get; set; } = STATUS.PENDING.ToString();
        public decimal TotalAmount { get; set; }

        public Guid? IdempotencyActorId { get; set; }
        public string? IdempotencyKey { get; set; }
        public string? IdempotencyFingerprint { get; set; }

        public ICollection<OrderItems> Items { get; set; } = new List<OrderItems>();
        public ICollection<Payments> Payments { get; set; } = new List<Payments>();
    }
}
