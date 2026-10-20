namespace Ecommerce.Domain.Entities.Product
{
    public class ProductImages
    {
        public Guid Id { get; set; }
        public Guid ProductId { get; set; }
        public Products Product { get; set; } = null!;
        public string Url { get; set; } = null!;
        public int SortOrder { get; set; }
        public bool IsPrimary { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
