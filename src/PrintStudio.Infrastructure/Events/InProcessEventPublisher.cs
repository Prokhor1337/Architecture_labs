using System.Collections;
using PrintStudio.Application.Common.Events;
using PrintStudio.Domain.Common;
namespace PrintStudio.Infrastructure.Events;

public sealed class InProcessEventPublisher(IServiceProvider services) : IDomainEventPublisher
{
    public async Task Publish(IReadOnlyList<IDomainEvent> events, CancellationToken ct)
    {
        foreach (var domainEvent in events)
        {
            var handlerType = typeof(IDomainEventHandler<>).MakeGenericType(domainEvent.GetType());
            var handle = handlerType.GetMethod(nameof(IDomainEventHandler<IDomainEvent>.Handle))!;
            var handlers = services.GetService(typeof(IEnumerable<>).MakeGenericType(handlerType)) as IEnumerable ?? Array.Empty<object>();
            foreach (var handler in handlers)
                await (Task)handle.Invoke(handler, [domainEvent, ct])!;
        }
    }
}
