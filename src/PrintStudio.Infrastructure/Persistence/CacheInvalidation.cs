using Microsoft.EntityFrameworkCore;
using PrintStudio.Application.Materials;
using PrintStudio.Application.Orders;
using PrintStudio.Domain.Materials;
using PrintStudio.Domain.Orders;
namespace PrintStudio.Infrastructure.Persistence;

internal static class CacheInvalidation
{
    public static IEnumerable<string> KeysForChanges(DbContext db) =>
        db.ChangeTracker.Entries()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .SelectMany(e => e.Entity switch
            {
                PrintOrder order => [OrderCacheKeys.Details(order.Id)],
                Material => [MaterialCacheKeys.Catalog],
                _ => Array.Empty<string>()
            });
}
