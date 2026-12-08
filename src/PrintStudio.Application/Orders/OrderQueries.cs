using PrintStudio.Application.Common;
namespace PrintStudio.Application.Orders;

public sealed class OrderQueries(IPrintOrderRepository orders)
{
    public async Task<IReadOnlyList<OrderDto>> List(CancellationToken ct = default) =>
        (await orders.List(ct)).OrderByDescending(o => o.PlacedAt).Select(OrderMapper.ToDto).ToArray();

    public async Task<OrderDto> Get(Guid id, CancellationToken ct = default) =>
        OrderMapper.ToDto(await orders.Find(id, ct) ?? throw new NotFoundException("Замовлення не знайдено."));
}
