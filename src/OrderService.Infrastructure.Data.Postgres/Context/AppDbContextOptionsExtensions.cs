using Microsoft.EntityFrameworkCore;
using OrderService.Infrastructure.Data.Postgres.Options;

namespace OrderService.Infrastructure.Data.Postgres.Context;

internal static class AppDbContextOptionsExtensions
{
    // Usado pela aplicação e pelo design-time, para que as migrations reflitam o modelo em execução.
    public static DbContextOptionsBuilder UsePostgres(this DbContextOptionsBuilder builder, PostgresOptions options) =>
        builder
            .UseNpgsql(options.ToConnectionString(), npgsql => npgsql.EnableRetryOnFailure())
            .UseSnakeCaseNamingConvention();
}
