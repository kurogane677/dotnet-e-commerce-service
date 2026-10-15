using Ecommerce.Application.Repositories;
using Ecommerce.Domain.Entities.User;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Persistence.Repositories;

internal class AuthRepository : BaseRepository, IAuthRepository
{
    public AuthRepository(DatabaseContext context) : base(context)
    {
    }

    public async Task<Users> CreateAsync(Users user, CancellationToken cancellationToken = default)
    {
        var entry = await Context.Users.AddAsync(user, cancellationToken);
        return entry.Entity;
    }

    public async Task<Users?> FindByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        return await Context.Users
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Email == email, cancellationToken);
    }

    public async Task<Users?> FindByUsernameAsync(string username, CancellationToken cancellationToken = default)
    {
        return await Context.Users
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Username == username, cancellationToken);
    }

    public async Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        return await Context.Users.AnyAsync(u => u.Email == email, cancellationToken);
    }

    public async Task<bool> ExistsByUsernameAsync(string username, CancellationToken cancellationToken = default)
    {
        return await Context.Users.AnyAsync(u => u.Username == username, cancellationToken);
    }
}
