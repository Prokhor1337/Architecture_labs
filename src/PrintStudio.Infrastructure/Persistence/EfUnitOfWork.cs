using Microsoft.EntityFrameworkCore;
using PrintStudio.Application.Common;
using PrintStudio.Application.Common.Events;
using PrintStudio.Domain.Common;
namespace PrintStudio.Infrastructure.Persistence;

public sealed class EfUnitOfWork(PrintStudioDbContext db, IDomainEventPublisher publisher) : IUnitOfWork
{
    public async Task Commit(CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            while (true)
            {
                var events = db.ChangeTracker.Entries<AggregateRoot>()
                    .SelectMany(e => e.Entity.DequeueEvents())
                    .ToList();
                await db.SaveChangesAsync(ct);
                if (events.Count == 0)
                    break;
                await publisher.Publish(events, ct);
            }
            await transaction.CommitAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConcurrencyConflictException("Дані змінено іншим запитом. Повторіть операцію.");
        }
    }
}
