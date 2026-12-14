namespace PrintStudio.Application.Common.Caching;

public interface IReadCache
{
    Task<T?> Get<T>(string key, CancellationToken ct) where T : class;
    Task Set<T>(string key, T value, TimeSpan ttl, CancellationToken ct) where T : class;
    Task Remove(string key, CancellationToken ct);
}

public sealed class CachingOptions
{
    public int OrderDetailsTtlSeconds { get; init; } = 60;
    public int MaterialCatalogTtlSeconds { get; init; } = 30;
}
