using PrintStudio.Application.Common.Events;
using PrintStudio.Domain.Materials;
namespace PrintStudio.Application.Notifications;

public sealed class LowStockAlert(INotificationSender sender) : IDomainEventHandler<MaterialRunningLow>
{
    public const string Recipient = "warehouse@printstudio.local";

    public Task Handle(MaterialRunningLow e, CancellationToken ct) =>
        sender.Send(Recipient, $"Закінчується {e.Title}: доступно {e.AvailableGrams} г. Потрібна закупівля.", ct);
}
