using PrintStudio.Application.Common;
using PrintStudio.Domain.Orders;
namespace PrintStudio.Application.Orders;

public sealed class OrdersService(
    IPrintOrderRepository orders,
    IUnitOfWork unitOfWork,
    OrderLineFactory lineFactory,
    FilamentReserver reserver,
    IEnumerable<IDiscountRule> discountRules,
    IClock clock,
    IOrderMapper mapper)
{
    public async Task<OrderDetailsDto> Place(CreateOrderCommand command, CancellationToken ct = default)
    {
        var lines = await lineFactory.Create(command.Items, ct);
        var order = PrintOrder.Place(new Email(command.Customer), lines, clock.Now, discountRules);
        await reserver.ReserveAll(order, ct);
        orders.Add(order);
        await unitOfWork.Commit(ct);
        return mapper.ToDetails(order);
    }

    public Task<OrderStatusDto> StartPrinting(Guid id, CancellationToken ct = default) => Change(id, o => o.StartPrinting(), ct);

    public Task<OrderStatusDto> Complete(Guid id, CancellationToken ct = default) => Change(id, o => o.Complete(), ct);

    public Task<OrderStatusDto> Cancel(Guid id, CancellationToken ct = default) => Change(id, o => o.Cancel(), ct);

    private async Task<OrderStatusDto> Change(Guid id, Action<PrintOrder> action, CancellationToken ct)
    {
        var order = await orders.FindById(id, ct) ?? throw new NotFoundException("Замовлення не знайдено.");
        action(order);
        await unitOfWork.Commit(ct);
        return mapper.ToStatus(order);
    }
}
