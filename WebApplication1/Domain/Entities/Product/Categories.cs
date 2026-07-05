using WebApplication1.Domain.entities;

namespace WebApplication1.Domain.Entities.Product
{
    public class Categories : BaseEntity
    {
        public string Name { get; set; } = null!;
        public Guid? ParentId { get; set; }
        public Categories? Parent { get; set; }
        public DateTime? DeletedAt { get; set; }
    }
}
