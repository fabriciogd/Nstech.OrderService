using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using OrderService.Application.Abstractions;

namespace OrderService.Infrastructure.Caching;

internal sealed class DistributedCacheService(IDistributedCache cache) : ICacheService
{
    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken)
        where T : class
    {
        var value = await cache.GetAsync(key, cancellationToken);

        return value is null ? null : JsonSerializer.Deserialize<T>(value);
    }

    public Task SetAsync<T>(string key, T value, TimeSpan ttl, CancellationToken cancellationToken)
        where T : class =>
        cache.SetAsync(
            key,
            JsonSerializer.SerializeToUtf8Bytes(value),
            new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = ttl },
            cancellationToken);

    public Task RemoveAsync(string key, CancellationToken cancellationToken) =>
        cache.RemoveAsync(key, cancellationToken);
}
