using PrintStudio.Application.Common;
using PrintStudio.Application.Common.Caching;
namespace PrintStudio.Application.Orders;

public interface IOrderQueries
{
    Task<IReadOnlyList<OrderSummaryDto>> List(CancellationToken ct = default);
    Task<OrderDetailsDto> Get(Guid id, CancellationToken ct = default);
}

public static class OrderCacheKeys
{
    public static string Details(Guid orderId) => $"order:{orderId:N}";
}

public sealed class OrderQueries(IPrintOrderRepository orders, IOrderMapper mapper) : IOrderQueries
{
    public async Task<IReadOnlyList<OrderSummaryDto>> List(CancellationToken ct = default) =>
        (await orders.ListAll(ct)).OrderByDescending(o => o.PlacedAt).Select(mapper.ToSummary).ToArray();

    public async Task<OrderDetailsDto> Get(Guid id, CancellationToken ct = default) =>
        mapper.ToDetails(await orders.FindById(id, ct) ?? throw new NotFoundException("Замовлення не знайдено."));
}

public sealed class CachedOrderQueries(OrderQueries inner, IReadCache cache, CachingOptions options) : IOrderQueries
{
    public Task<IReadOnlyList<OrderSummaryDto>> List(CancellationToken ct = default) => inner.List(ct);

    public async Task<OrderDetailsDto> Get(Guid id, CancellationToken ct = default)
    {
        var key = OrderCacheKeys.Details(id);
        if (await cache.Get<OrderDetailsDto>(key, ct) is { } cached)
            return cached;
        var details = await inner.Get(id, ct);
        await cache.Set(key, details, TimeSpan.FromSeconds(options.OrderDetailsTtlSeconds), ct);
        return details;
    }
}
