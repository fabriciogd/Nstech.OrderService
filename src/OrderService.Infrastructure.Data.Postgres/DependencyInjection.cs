using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrderService.Application.Abstractions;
using OrderService.Infrastructure.Data.Postgres.Context;
using OrderService.Infrastructure.Data.Postgres.Options;
using OrderService.Infrastructure.Data.Postgres.Repositories;
using OrderService.Infrastructure.Data.Postgres.Seeds;

namespace OrderService.Infrastructure.Data.Postgres;

public static class DependencyInjection
{
    public static IServiceCollection AddPostgres(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<PostgresOptions>()
            .Bind(configuration.GetSection(PostgresOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<DatabaseOptions>()
            .Bind(configuration.GetSection(DatabaseOptions.SectionName));

        services.AddDbContext<AppDbContext>((provider, options) =>
            options.UsePostgres(provider.GetRequiredService<IOptions<PostgresOptions>>().Value));

        services.AddSingleton(TimeProvider.System);
        services.AddScoped<ISeeder, CustomerSeeder>();
        services.AddScoped<ISeeder, UserSeeder>();
        services.AddScoped<ISeeder, ProductSeeder>();
        services.AddScoped<ISeeder, StockSeeder>();
        services.AddScoped<ISeeder, OrderSeeder>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ICustomerRepository, CustomerRepository>();
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IStockRepository, StockRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<DatabaseSeeder>();
        services.AddScoped<DatabaseInitializer>();

        services.AddHealthChecks()
            .AddNpgSql(
                provider => provider.GetRequiredService<IOptions<PostgresOptions>>().Value.ToConnectionString(),
                name: "postgres");

        return services;
    }

    /// <summary>Aplica as migrations e o seed conforme a seção <c>Database</c>.</summary>
    public static async Task InitializeDatabaseAsync(
        this IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(cancellationToken);
    }
}
