namespace PrintStudio.Application.Production;

public sealed record QueueItemDto(Guid OrderId, DateTimeOffset QueuedAt, bool Printing);

public interface IPrintQueueWriter
{
    Task Enqueue(Guid orderId, DateTimeOffset at, CancellationToken ct);
    Task MarkPrinting(Guid orderId, CancellationToken ct);
    Task Remove(Guid orderId, CancellationToken ct);
}

public interface IPrintQueueReader
{
    Task<IReadOnlyList<QueueItemDto>> List(CancellationToken ct);
}
