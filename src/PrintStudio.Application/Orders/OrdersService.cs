using PrintStudio.Application.Common;
using PrintStudio.Application.Common.Events;
using PrintStudio.Domain.Orders;
namespace PrintStudio.Application.Orders;

public sealed class OrdersService(
    IPrintOrderRepository orders,
    OrderLineFactory lineFactory,
    FilamentReserver reserver,
    IEnumerable<IDiscountRule> discountRules,
    IClock clock,
    IDomainEventPublisher events,
    IOrderMapper mapper)
{
    public async Task<OrderDto> Place(string? customer, IReadOnlyList<OrderItemRequest>? items, CancellationToken ct = default)
    {
        var lines = await lineFactory.Create(items, ct);
        var order = PrintOrder.Place(new Email(customer), lines, clock.Now, discountRules);
        await reserver.ReserveAll(order, ct);
        await orders.Add(order, ct);
        await events.Publish(order.DequeueEvents(), ct);
        return mapper.ToDto(order);
    }

    public Task<OrderDto> StartPrinting(Guid id, CancellationToken ct = default) => Change(id, o => o.StartPrinting(), ct);

    public Task<OrderDto> Complete(Guid id, CancellationToken ct = default) => Change(id, o => o.Complete(), ct);

    public Task<OrderDto> Cancel(Guid id, CancellationToken ct = default) => Change(id, o => o.Cancel(), ct);

    private async Task<OrderDto> Change(Guid id, Action<PrintOrder> action, CancellationToken ct)
    {
        var order = await orders.Find(id, ct) ?? throw new NotFoundException("Замовлення не знайдено.");
        action(order);
        await orders.Update(order, ct);
        await events.Publish(order.DequeueEvents(), ct);
        return mapper.ToDto(order);
    }
}
