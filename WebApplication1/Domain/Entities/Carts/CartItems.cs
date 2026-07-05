using WebApplication1.Domain.Entities.Product;
using WebApplication1.Domain.Entities.User;

namespace WebApplication1.Domain.Entities.Carts
{
    public class CartItems
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public Users User { get; set; } = null!;
        public Guid ProductId { get; set; }
        public Products Product { get; set; } = null!;
        public int Quantity { get; set; } = 1;
        public DateTime AddedAt { get; set; } = DateTime.UtcNow;
    }
}
