using PrintStudio.Application.Common.Events;
using PrintStudio.Domain.Common;
namespace PrintStudio.Infrastructure.Events;

public interface IEventSubscription
{
    bool Accepts(IDomainEvent domainEvent);
    Task Deliver(IDomainEvent domainEvent, CancellationToken ct);
}

public sealed class EventSubscription<TEvent, THandler>(THandler handler) : IEventSubscription
    where TEvent : IDomainEvent
    where THandler : IDomainEventHandler<TEvent>
{
    public bool Accepts(IDomainEvent domainEvent) => domainEvent is TEvent;

    public Task Deliver(IDomainEvent domainEvent, CancellationToken ct) => handler.Handle((TEvent)domainEvent, ct);
}
