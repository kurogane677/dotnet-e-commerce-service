using WebApplication1.Domain.Commons.Interfaces;
using WebApplication1.Domain.Entities.User;
using WebApplication1.Infrastructure.Persistances;

namespace WebApplication1.Domain.Repositories
{
    public class AuthRepository : BaseRepository
    {
        public AuthRepository(DatabaseContext context) : base(context)
        {
        }

        public async Task<Users> create(Users user)
        {
            var userDb = await this.context.Users.AddAsync(user);
            await save();

            return userDb.Entity;
        }

        public async Task<Users?> findOneByArgs(string args)
        {
            return context.Users.FirstOrDefault(u => u.Email == args);
        }

        public async Task update()
        {
            await this.context.SaveChangesAsync();
        }
    }
}
