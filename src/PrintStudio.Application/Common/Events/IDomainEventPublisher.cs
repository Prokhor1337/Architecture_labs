using PrintStudio.Domain.Common;
namespace PrintStudio.Application.Common.Events;

public interface IDomainEventPublisher
{
    Task Publish(IReadOnlyList<IDomainEvent> events, CancellationToken ct);
}
