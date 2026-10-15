namespace Ecommerce.Persistence.Repositories;

internal abstract class BaseRepository
{
    protected readonly DatabaseContext Context;

    protected BaseRepository(DatabaseContext context)
    {
        Context = context;
    }
}
