using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using OrderService.Application.Abstractions;
using StackExchange.Redis;

namespace OrderService.Infrastructure.Caching;

public static class DependencyInjection
{
    // Curto de propósito: um Redis lento ou fora do ar não deve segurar os requests.
    private const int RedisTimeoutMilliseconds = 1000;

    /// <summary>Registra o cache em Redis ou em memória conforme a seção <c>Cache</c>.</summary>
    public static IServiceCollection AddCaching(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection(CacheOptions.SectionName).Get<CacheOptions>() ?? new CacheOptions();

        services.AddSingleton<ICacheService, DistributedCacheService>();

        if (string.IsNullOrWhiteSpace(options.ConnectionString))
        {
            return services.AddDistributedMemoryCache();
        }

        services.AddStackExchangeRedisCache(redis =>
        {
            var connection = ConfigurationOptions.Parse(options.ConnectionString);
            connection.AbortOnConnectFail = false;
            connection.ConnectTimeout = RedisTimeoutMilliseconds;
            connection.AsyncTimeout = RedisTimeoutMilliseconds;
            // Sem conexão, o comando falha na hora em vez de esperar na fila.
            connection.BacklogPolicy = BacklogPolicy.FailFast;

            redis.ConfigurationOptions = connection;
            redis.InstanceName = options.InstanceName;
        });

        // Degraded: a Api continua respondendo sem o cache.
        services.AddHealthChecks()
            .AddRedis(
                options.ConnectionString,
                name: "redis",
                failureStatus: HealthStatus.Degraded,
                timeout: TimeSpan.FromSeconds(2));

        return services;
    }
}
