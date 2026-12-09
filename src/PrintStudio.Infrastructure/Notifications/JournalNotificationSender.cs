using PrintStudio.Application.Common;
using PrintStudio.Application.Notifications;
namespace PrintStudio.Infrastructure.Notifications;

public sealed class JournalNotificationSender(IClock clock) : INotificationSender, INotificationJournal
{
    private const int Capacity = 200;
    private readonly List<NotificationDto> _sent = [];
    private readonly Lock _sync = new();

    public Task Send(string recipient, string text, CancellationToken ct)
    {
        lock (_sync)
        {
            _sent.Add(new NotificationDto(clock.Now, recipient, text));
            if (_sent.Count > Capacity)
                _sent.RemoveAt(0);
        }
        return Task.CompletedTask;
    }

    public IReadOnlyList<NotificationDto> Recent(int count)
    {
        lock (_sync)
            return _sent.TakeLast(count).ToList();
    }
}
