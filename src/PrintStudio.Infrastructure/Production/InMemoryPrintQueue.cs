using System.Collections.Concurrent;
using PrintStudio.Application.Production;
namespace PrintStudio.Infrastructure.Production;

public sealed class InMemoryPrintQueue : IPrintQueueWriter, IPrintQueueReader
{
    private readonly ConcurrentDictionary<Guid, QueueItem> _items = new();

    public Task Enqueue(Guid orderId, DateTimeOffset at, CancellationToken ct)
    {
        _items.TryAdd(orderId, new QueueItem(orderId, at, false));
        return Task.CompletedTask;
    }

    public Task MarkPrinting(Guid orderId, CancellationToken ct)
    {
        if (_items.TryGetValue(orderId, out var item))
            _items[orderId] = item with { Printing = true };
        return Task.CompletedTask;
    }

    public Task Remove(Guid orderId, CancellationToken ct)
    {
        _items.TryRemove(orderId, out _);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<QueueItem>> List(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<QueueItem>>(_items.Values.OrderBy(i => i.QueuedAt).ToList());
}
