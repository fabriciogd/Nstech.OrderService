namespace OrderService.Infrastructure.Caching;

public sealed class CacheOptions
{
    public const string SectionName = "Cache";

    /// <summary>Endereço do Redis; vazio mantém o cache na memória do processo.</summary>
    public string ConnectionString { get; init; } = string.Empty;

    /// <summary>Prefixo de todas as chaves no Redis.</summary>
    public string InstanceName { get; init; } = string.Empty;
}
