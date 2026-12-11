using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;
using OrderService.Infrastructure.Data.Postgres.Options;

namespace OrderService.Infrastructure.Data.Postgres.Context;

/// <summary>Permite usar o <c>dotnet ef</c> sem subir a Api.</summary>
public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var apiDirectory = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", "OrderService.Api"));

        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(apiDirectory, "appsettings.json"), optional: true)
            .AddJsonFile(Path.Combine(apiDirectory, "appsettings.Development.json"), optional: true)
            .AddEnvironmentVariables()
            .Build();

        var postgres = configuration.GetSection(PostgresOptions.SectionName).Get<PostgresOptions>()
            ?? new PostgresOptions();

        var options = new DbContextOptionsBuilder<AppDbContext>();
        options.UsePostgres(postgres);

        return new AppDbContext(options.Options);
    }
}
