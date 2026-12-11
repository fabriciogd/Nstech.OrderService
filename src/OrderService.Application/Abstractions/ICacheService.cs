namespace OrderService.Application.Abstractions;

public interface ICacheService
{
    /// <summary>Devolve <c>null</c> quando a chave não está no cache.</summary>
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken)
        where T : class;

    Task SetAsync<T>(string key, T value, TimeSpan ttl, CancellationToken cancellationToken)
        where T : class;

    Task RemoveAsync(string key, CancellationToken cancellationToken);
}
