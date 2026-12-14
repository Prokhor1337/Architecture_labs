using Microsoft.EntityFrameworkCore;
using PrintStudio.Application.Common;
using PrintStudio.Application.Common.Caching;
using PrintStudio.Application.Common.Events;
using PrintStudio.Domain.Common;
namespace PrintStudio.Infrastructure.Persistence;

public sealed class EfUnitOfWork(PrintStudioDbContext db, IDomainEventPublisher publisher, IReadCache cache) : IUnitOfWork
{
    public async Task Commit(CancellationToken ct)
    {
        var staleKeys = new HashSet<string>();
        await using (var transaction = await db.Database.BeginTransactionAsync(ct))
        {
            try
            {
                while (true)
                {
                    var events = db.ChangeTracker.Entries<AggregateRoot>()
                        .SelectMany(e => e.Entity.DequeueEvents())
                        .ToList();
                    staleKeys.UnionWith(CacheInvalidation.KeysForChanges(db));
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

        foreach (var key in staleKeys)
            await cache.Remove(key, ct);
    }
}
