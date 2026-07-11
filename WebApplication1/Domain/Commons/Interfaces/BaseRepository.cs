using WebApplication1.Infrastructure.Persistances;

namespace WebApplication1.Domain.Commons.Interfaces
{
    public class BaseRepository
    {
        protected readonly DatabaseContext context;

        public BaseRepository(DatabaseContext context)
        {
            this.context = context;
        }

        protected async Task save()
        {
            await this.context.SaveChangesAsync();
            return;
        }
    }
}
