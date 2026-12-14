using PrintStudio.Application.Common;
using PrintStudio.Application.Materials;
using PrintStudio.Application.Orders;
using PrintStudio.Domain.Common;
namespace PrintStudio.Infrastructure.Integration;

public sealed class FilamentSupplyAdapter(IMaterialStock stock) : IFilamentPricing, IFilamentReservation, IFilamentAvailability
{
    public async Task<FilamentOffer> Offer(Guid materialId, CancellationToken ct)
    {
        var item = await Translate(() => stock.Describe(materialId, ct));
        return new FilamentOffer(item.Id, item.Title, item.PricePerGram);
    }

    public Task Reserve(Guid materialId, int grams, CancellationToken ct) =>
        Translate(async () => { await stock.Reserve(materialId, grams, ct); return true; });

    public Task Release(Guid materialId, int grams, CancellationToken ct) =>
        Translate(async () => { await stock.Release(materialId, grams, ct); return true; });

    public async Task<FilamentStock?> Find(Guid materialId, CancellationToken ct)
    {
        try
        {
            var item = await stock.Describe(materialId, ct);
            return new FilamentStock(item.Title, item.AvailableGrams);
        }
        catch (NotFoundException) { return null; }
    }

    private static async Task<T> Translate<T>(Func<Task<T>> action)
    {
        try { return await action(); }
        catch (NotFoundException) { throw new DomainException("Вказаного матеріалу немає в каталозі."); }
    }
}
