using PrintStudio.Application.Common;
namespace PrintStudio.Application.Orders;

public sealed class OrderQueries(IPrintOrderRepository orders, IOrderMapper mapper)
{
    public async Task<IReadOnlyList<OrderSummaryDto>> List(CancellationToken ct = default) =>
        (await orders.ListAll(ct)).OrderByDescending(o => o.PlacedAt).Select(mapper.ToSummary).ToArray();

    public async Task<OrderDetailsDto> Get(Guid id, CancellationToken ct = default) =>
        mapper.ToDetails(await orders.FindById(id, ct) ?? throw new NotFoundException("Замовлення не знайдено."));
}
