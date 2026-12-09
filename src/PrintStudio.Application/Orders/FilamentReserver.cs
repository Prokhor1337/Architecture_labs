using PrintStudio.Domain.Orders;
namespace PrintStudio.Application.Orders;

public sealed class FilamentReserver(IFilamentReservation reservation)
{
    public async Task ReserveAll(PrintOrder order, CancellationToken ct)
    {
        foreach (var need in order.MaterialNeeds())
            await reservation.Reserve(need.MaterialId, need.Grams, ct);
    }
}
