using PrintStudio.Application.Common.Events;
using PrintStudio.Domain.Materials;
namespace PrintStudio.Application.Notifications;

public sealed class LowStockAlert(INotificationSender sender, StudioContacts contacts) : IDomainEventHandler<MaterialRunningLow>
{
    public Task Handle(MaterialRunningLow e, CancellationToken ct) =>
        sender.Send(contacts.WarehouseEmail, $"Закінчується {e.Title}: доступно {e.AvailableGrams} г. Потрібна закупівля.", ct);
}
