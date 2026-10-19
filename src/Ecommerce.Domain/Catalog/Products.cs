using NpgsqlTypes;
using Ecommerce.Domain.Entities;

namespace Ecommerce.Domain.Entities.Product
{
    public class Products : BaseEntity
    {
        public Guid? CategoryId { get; set; }
        public Categories? Category { get; set; }
        public string Name { get; set; } = "";
        public string? Description { get; set; }
        public decimal Price { get; set; }
        public string Sku { get; set; } = "";
        public Guid? IdempotencyActorId { get; set; }
        public string? IdempotencyKey { get; set; }
        public string? IdempotencyFingerprint { get; set; }
        public int StockQty { get; set; }
        public bool IsActive { get; set; } = true;

        // JSONB column, e.g. {"color":"red","size":"M"}
        public string? AttributesJson { get; set; }

        // Generated column (search_vector) - read-only from EF's perspective
        public NpgsqlTsVector? SearchVector { get; set; }
        public DateTime? DeletedAt { get; set; }
        public ICollection<ProductImages> Images { get; set; } = new List<ProductImages>();
        public ICollection<ProductReviews> Reviews { get; set; } = new List<ProductReviews>();
    }
}
