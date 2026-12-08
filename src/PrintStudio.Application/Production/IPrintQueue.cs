namespace PrintStudio.Application.Production;

public sealed record QueueItem(Guid OrderId, DateTimeOffset QueuedAt, bool Printing);

public interface IPrintQueueWriter
{
    Task Enqueue(Guid orderId, DateTimeOffset at, CancellationToken ct);
    Task MarkPrinting(Guid orderId, CancellationToken ct);
    Task Remove(Guid orderId, CancellationToken ct);
}

public interface IPrintQueueReader
{
    Task<IReadOnlyList<QueueItem>> List(CancellationToken ct);
}
