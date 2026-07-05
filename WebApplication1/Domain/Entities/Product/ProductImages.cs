namespace WebApplication1.Domain.Entities.Product
{
    public class ProductImages
    {
        public Guid Id { get; set; }
        public Guid ProductId { get; set; }
        public Products Product { get; set; } = null!;
        public string Url { get; set; } = null!;
        public int SortOrder { get; set; }
    }
}
