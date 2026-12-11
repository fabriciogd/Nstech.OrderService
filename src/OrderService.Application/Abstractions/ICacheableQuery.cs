namespace OrderService.Application.Abstractions;

/// <summary>Query cujo resultado pode ser respondido pelo cache.</summary>
public interface ICacheableQuery
{
    /// <summary>Inclui a versão do contrato e tudo o que muda o resultado.</summary>
    string CacheKey { get; }

    TimeSpan Ttl { get; }
}
