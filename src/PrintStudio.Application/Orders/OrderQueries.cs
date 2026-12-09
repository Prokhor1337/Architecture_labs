using PrintStudio.Application.Common;
namespace PrintStudio.Application.Orders;

public sealed class OrderQueries(IPrintOrderRepository orders, IOrderMapper mapper)
{
    public async Task<IReadOnlyList<OrderDto>> List(CancellationToken ct = default) =>
        (await orders.ListAll(ct)).OrderByDescending(o => o.PlacedAt).Select(mapper.ToDto).ToArray();

    public async Task<OrderDto> Get(Guid id, CancellationToken ct = default) =>
        mapper.ToDto(await orders.FindById(id, ct) ?? throw new NotFoundException("Замовлення не знайдено."));
}
