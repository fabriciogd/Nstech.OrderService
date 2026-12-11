using Microsoft.EntityFrameworkCore;
using OrderService.Infrastructure.Data.Postgres.Context;

namespace OrderService.Infrastructure.Data.Postgres.Seeds;

public sealed class DatabaseSeeder(AppDbContext context, IEnumerable<ISeeder> seeders)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        // Com retry habilitado, a transação precisa ser executada pela estratégia do EF Core.
        var strategy = context.Database.CreateExecutionStrategy();

        await strategy.ExecuteAsync(async () =>
        {
            context.ChangeTracker.Clear();
            await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

            foreach (var seeder in seeders.OrderBy(seeder => seeder.Order))
            {
                await seeder.SeedAsync(context, cancellationToken);
                await context.SaveChangesAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
        });
    }
}
