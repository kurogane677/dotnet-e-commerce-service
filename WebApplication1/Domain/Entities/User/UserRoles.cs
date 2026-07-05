namespace WebApplication1.Domain.Entities.User
{
    public class UserRoles
    {
        public Guid UserId { get; set; }
        public Users User { get; set; } = null!;
        public Guid RoleId { get; set; }
        public Roles Role { get; set; } = null!;
        public DateTime AssignedAt { get; set; } = DateTime.UtcNow;
    }
}
