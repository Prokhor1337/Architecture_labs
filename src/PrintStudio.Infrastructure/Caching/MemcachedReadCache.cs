using System.Text.Json;
using Enyim.Caching;
using Microsoft.Extensions.Logging;
using PrintStudio.Application.Common.Caching;
namespace PrintStudio.Infrastructure.Caching;

public sealed class CacheStatistics
{
    private long _hits, _misses, _failures, _removals;

    public long Hits => Interlocked.Read(ref _hits);
    public long Misses => Interlocked.Read(ref _misses);
    public long Failures => Interlocked.Read(ref _failures);
    public long Removals => Interlocked.Read(ref _removals);

    internal void Hit() => Interlocked.Increment(ref _hits);
    internal void Miss() => Interlocked.Increment(ref _misses);
    internal void Failure() => Interlocked.Increment(ref _failures);
    internal void Removal() => Interlocked.Increment(ref _removals);
}

public sealed class MemcachedReadCache(IMemcachedClient client, CacheStatistics stats, ILogger<MemcachedReadCache> logger) : IReadCache
{
    private const string Prefix = "printstudio:";

    public async Task<T?> Get<T>(string key, CancellationToken ct) where T : class
    {
        try
        {
            var result = await client.GetAsync<string>(Prefix + key);
            if (result.Success && result.Value is { } json)
            {
                stats.Hit();
                return JsonSerializer.Deserialize<T>(json);
            }
            stats.Miss();
            return null;
        }
        catch (Exception ex)
        {
            stats.Failure();
            logger.LogWarning(ex, "Кеш недоступний під час читання {Key}, дані беруться з бази", key);
            return null;
        }
    }

    public async Task Set<T>(string key, T value, TimeSpan ttl, CancellationToken ct) where T : class
    {
        try
        {
            if (!await client.SetAsync(Prefix + key, JsonSerializer.Serialize(value), ttl))
                stats.Failure();
        }
        catch (Exception ex)
        {
            stats.Failure();
            logger.LogWarning(ex, "Не вдалося записати {Key} у кеш", key);
        }
    }

    public async Task Remove(string key, CancellationToken ct)
    {
        try
        {
            await client.RemoveAsync(Prefix + key);
            stats.Removal();
        }
        catch (Exception ex)
        {
            stats.Failure();
            logger.LogWarning(ex, "Не вдалося видалити {Key} з кешу, запис застаріє через TTL", key);
        }
    }
}
