using WebApplication1.Domain.entities;
using WebApplication1.Domain.Entities.User;

namespace WebApplication1.Domain.Entities.Product
{
    public class ProductReviews : BaseEntity
    {
        public Guid ProductId { get; set; }
        public Products Product { get; set; } = null!;
        public Guid UserId { get; set; }
        public Users User { get; set; } = null!;
        public short Rating { get; set; }
        public string? Comment { get; set; }
        public DateTime? DeletedAt { get; set; }
    }
}
