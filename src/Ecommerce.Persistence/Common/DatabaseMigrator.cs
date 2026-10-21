using Ecommerce.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Persistence.Common;

internal sealed class DatabaseMigrator(DatabaseContext context) : IDatabaseMigrator
{
    public async Task MigrateAsync(CancellationToken cancellationToken = default)
    {
        await context.Database.MigrateAsync(cancellationToken);
    }
}
