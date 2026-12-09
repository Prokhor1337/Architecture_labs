using Microsoft.EntityFrameworkCore;
using PrintStudio.Application.Production;
using PrintStudio.Infrastructure.Persistence;
namespace PrintStudio.Infrastructure.Production;

public sealed class PrintQueueEntry
{
    public Guid OrderId { get; set; }
    public DateTimeOffset QueuedAt { get; set; }
    public bool Printing { get; set; }
}

public sealed class EfPrintQueue(PrintStudioDbContext db) : IPrintQueueWriter, IPrintQueueReader
{
    public Task Enqueue(Guid orderId, DateTimeOffset at, CancellationToken ct)
    {
        db.PrintQueue.Add(new PrintQueueEntry { OrderId = orderId, QueuedAt = at });
        return Task.CompletedTask;
    }

    public async Task MarkPrinting(Guid orderId, CancellationToken ct)
    {
        var entry = await db.PrintQueue.FindAsync([orderId], ct);
        if (entry is not null)
            entry.Printing = true;
    }

    public async Task Remove(Guid orderId, CancellationToken ct)
    {
        var entry = await db.PrintQueue.FindAsync([orderId], ct);
        if (entry is not null)
            db.PrintQueue.Remove(entry);
    }

    public async Task<IReadOnlyList<QueueItemDto>> List(CancellationToken ct) =>
        (await db.PrintQueue.AsNoTracking().ToListAsync(ct))
            .OrderBy(e => e.QueuedAt)
            .Select(e => new QueueItemDto(e.OrderId, e.QueuedAt, e.Printing))
            .ToList();
}
