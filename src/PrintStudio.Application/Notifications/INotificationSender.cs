namespace PrintStudio.Application.Notifications;

public sealed record Notification(DateTimeOffset SentAt, string Recipient, string Text);

public interface INotificationSender
{
    Task Send(string recipient, string text, CancellationToken ct);
}

public interface INotificationJournal
{
    IReadOnlyList<Notification> Recent(int count);
}
