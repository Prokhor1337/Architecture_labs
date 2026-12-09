namespace PrintStudio.Application.Notifications;

public sealed record NotificationDto(DateTimeOffset SentAt, string Recipient, string Text);

public interface INotificationSender
{
    Task Send(string recipient, string text, CancellationToken ct);
}

public interface INotificationJournal
{
    IReadOnlyList<NotificationDto> Recent(int count);
}
