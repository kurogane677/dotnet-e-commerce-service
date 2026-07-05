using WebApplication1.Domain.entities;

namespace WebApplication1.Domain.Entities.User
{
    public class Addresses : BaseEntity
    {
        public Guid UserId { get; set; }
        public Users User { get; set; } = null!;
        public string? Label { get; set; }
        public string Line1 { get; set; } = null!;
        public string? Line2 { get; set; }
        public string City { get; set; } = null!;
        public string? State { get; set; }
        public string? PostalCode { get; set; }
        public string Country { get; set; } = null!;
        public bool IsDefault { get; set; }
    }
}
