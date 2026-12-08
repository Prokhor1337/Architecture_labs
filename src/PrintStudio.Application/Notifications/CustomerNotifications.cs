using PrintStudio.Application.Common.Events;
using PrintStudio.Domain.Orders;
namespace PrintStudio.Application.Notifications;

public sealed class CustomerNotifications(INotificationSender sender) :
    IDomainEventHandler<OrderPlaced>,
    IDomainEventHandler<OrderCompleted>,
    IDomainEventHandler<OrderCancelled>
{
    public Task Handle(OrderPlaced e, CancellationToken ct) =>
        sender.Send(e.Customer, $"Замовлення {Short(e.OrderId)} прийнято. До сплати {e.Total:0.00} грн.", ct);

    public Task Handle(OrderCompleted e, CancellationToken ct) =>
        sender.Send(e.Customer, $"Замовлення {Short(e.OrderId)} надруковано, його можна забрати.", ct);

    public Task Handle(OrderCancelled e, CancellationToken ct) =>
        sender.Send(e.Customer, $"Замовлення {Short(e.OrderId)} скасовано.", ct);

    private static string Short(Guid id) => id.ToString()[..8];
}
