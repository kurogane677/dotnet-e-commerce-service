using WebApplication1.Domain.entities;

namespace WebApplication1.Domain.Entities.User
{
    public class Roles : BaseEntity
    {
        public string Name { get; set; } = "";
        public string? Description { get; set; }
        public ICollection<UserRoles> UserRoles { get; set; } = new List<UserRoles>();
    }
}
