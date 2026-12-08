using System.Collections.Concurrent;
using PrintStudio.Domain.Common;
namespace PrintStudio.Infrastructure.Persistence;

public abstract class InMemoryStore<T> where T : Entity
{
    protected readonly ConcurrentDictionary<Guid, T> Items = new();

    public Task<T?> Find(Guid id, CancellationToken ct) => Task.FromResult(Items.GetValueOrDefault(id));

    public Task<IReadOnlyList<T>> List(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<T>>(Items.Values.ToList());

    public Task Add(T item, CancellationToken ct)
    {
        if (!Items.TryAdd(item.Id, item))
            throw new InvalidOperationException($"{typeof(T).Name} {item.Id} вже збережено.");
        return Task.CompletedTask;
    }

    public Task Update(T item, CancellationToken ct)
    {
        Items[item.Id] = item;
        return Task.CompletedTask;
    }
}
