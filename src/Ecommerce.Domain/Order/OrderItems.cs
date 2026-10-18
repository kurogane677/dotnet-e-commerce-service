using Ecommerce.Domain.Entities;
using Ecommerce.Domain.Entities.Product;

namespace Ecommerce.Domain.Entities.Transactions
{
    public class OrderItems : BaseEntity
    {
        public Guid OrderId { get; set; }
        public Orders Order { get; set; } = null!;
        public Guid ProductId { get; set; }
        public Products Product { get; set; } = null!;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
    }
}
