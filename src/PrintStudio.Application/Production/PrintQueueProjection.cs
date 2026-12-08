using PrintStudio.Application.Common;
using PrintStudio.Application.Common.Events;
using PrintStudio.Domain.Orders;
namespace PrintStudio.Application.Production;

public sealed class PrintQueueProjection(IPrintQueueWriter queue, IClock clock) :
    IDomainEventHandler<OrderPlaced>,
    IDomainEventHandler<OrderPrintingStarted>,
    IDomainEventHandler<OrderCompleted>,
    IDomainEventHandler<OrderCancelled>
{
    public Task Handle(OrderPlaced e, CancellationToken ct) => queue.Enqueue(e.OrderId, clock.Now, ct);

    public Task Handle(OrderPrintingStarted e, CancellationToken ct) => queue.MarkPrinting(e.OrderId, ct);

    public Task Handle(OrderCompleted e, CancellationToken ct) => queue.Remove(e.OrderId, ct);

    public Task Handle(OrderCancelled e, CancellationToken ct) => queue.Remove(e.OrderId, ct);
}
