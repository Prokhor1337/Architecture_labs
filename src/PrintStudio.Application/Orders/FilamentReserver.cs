using PrintStudio.Domain.Common;
using PrintStudio.Domain.Orders;
namespace PrintStudio.Application.Orders;

public sealed class FilamentReserver(IFilamentReservation reservation)
{
    public async Task ReserveAll(PrintOrder order, CancellationToken ct)
    {
        var reserved = new List<MaterialUsage>();
        try
        {
            foreach (var need in order.MaterialNeeds())
            {
                await reservation.Reserve(need.MaterialId, need.Grams, ct);
                reserved.Add(need);
            }
        }
        catch (DomainException)
        {
            foreach (var r in reserved)
                await reservation.Release(r.MaterialId, r.Grams, ct);
            throw;
        }
    }
}
