using PrintStudio.Application.Common.Events;
using PrintStudio.Domain.Common;
namespace PrintStudio.Infrastructure.Events;

public sealed class InProcessEventPublisher(Func<IEnumerable<IEventSubscription>> subscriptions) : IDomainEventPublisher
{
    public async Task Publish(IReadOnlyList<IDomainEvent> events, CancellationToken ct)
    {
        foreach (var domainEvent in events)
            foreach (var subscription in subscriptions().Where(s => s.Accepts(domainEvent)))
                await subscription.Deliver(domainEvent, ct);
    }
}
