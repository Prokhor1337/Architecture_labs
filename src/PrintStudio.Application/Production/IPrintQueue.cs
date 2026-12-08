namespace PrintStudio.Application.Production;

public sealed record QueueItem(Guid OrderId, DateTimeOffset QueuedAt, bool Printing);

public interface IPrintQueue
{
    Task Enqueue(Guid orderId, DateTimeOffset at, CancellationToken ct);
    Task MarkPrinting(Guid orderId, CancellationToken ct);
    Task Remove(Guid orderId, CancellationToken ct);
    Task<IReadOnlyList<QueueItem>> List(CancellationToken ct);
}
