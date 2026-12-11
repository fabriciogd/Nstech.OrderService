using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrderService.Domain.Resources;
using OrderService.Infrastructure.Data.Postgres.Context;
using OrderService.Infrastructure.Data.Postgres.Options;
using OrderService.Infrastructure.Data.Postgres.Seeds;

namespace OrderService.Infrastructure.Data.Postgres;

internal sealed class DatabaseInitializer(
    AppDbContext context,
    DatabaseSeeder seeder,
    IOptions<DatabaseOptions> options,
    ILogger<DatabaseInitializer> logger)
{
    private const string Service = nameof(DatabaseInitializer);

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation(LogTemplate.StartService, Service);

        try
        {
            if (options.Value.ApplyMigrationsOnStartup)
            {
                var pending = (await context.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();
                await context.Database.MigrateAsync(cancellationToken);

                logger.LogInformation(
                    LogTemplate.EndService,
                    Service,
                    string.Format(Message.MigrationsApplied, pending.Count));
            }

            if (options.Value.SeedOnStartup)
            {
                await seeder.SeedAsync(cancellationToken);
                logger.LogInformation(LogTemplate.EndService, Service, Message.SeedCompleted);
            }
        }
        catch (Exception exception)
        {
            logger.LogError(exception, LogTemplate.ErrorService, Service, exception.Message);
            throw;
        }
    }
}
