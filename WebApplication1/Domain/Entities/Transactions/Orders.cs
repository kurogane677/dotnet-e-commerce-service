using WebApplication1.Domain.Commons.Enums;
using WebApplication1.Domain.entities;
using WebApplication1.Domain.Entities.User;

namespace WebApplication1.Domain.Entities.Transactions
{
    public class Orders : BaseEntity
    {
        public Guid UserId { get; set; }
        public Users User { get; set; } = null!;
        public Guid? ShippingAddressId { get; set; }
        public Addresses? ShippingAddress { get; set; }
        public string Status { get; set; } = STATUS.PENDING.ToString();
        public decimal TotalAmount { get; set; }

        public ICollection<OrderItems> Items { get; set; } = new List<OrderItems>();
        public ICollection<Payments> Payments { get; set; } = new List<Payments>();
    }
}
