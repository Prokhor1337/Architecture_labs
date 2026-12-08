using PrintStudio.Application.Common.Events;
using PrintStudio.Application.Materials;
using PrintStudio.Domain.Orders;
namespace PrintStudio.Infrastructure.Integration;

public sealed class FilamentOnOrderFinished(MaterialsService materials) :
    IDomainEventHandler<OrderCompleted>,
    IDomainEventHandler<OrderCancelled>
{
    public async Task Handle(OrderCompleted e, CancellationToken ct)
    {
        foreach (var usage in e.Materials)
            await materials.Consume(usage.MaterialId, usage.Grams, ct);
    }

    public async Task Handle(OrderCancelled e, CancellationToken ct)
    {
        foreach (var usage in e.Materials)
            await materials.Release(usage.MaterialId, usage.Grams, ct);
    }
}
