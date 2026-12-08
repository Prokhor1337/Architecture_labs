using PrintStudio.Application.Common;
using PrintStudio.Application.Materials;
using PrintStudio.Application.Orders;
using PrintStudio.Domain.Common;
namespace PrintStudio.Infrastructure.Integration;

public sealed class FilamentSupplyAdapter(MaterialsService materials) : IFilamentSupply
{
    public async Task<FilamentOffer> Offer(Guid materialId, CancellationToken ct)
    {
        var m = await Call(() => materials.Get(materialId, ct));
        return new FilamentOffer(m.Id, $"{m.Kind} {m.Color}", m.PricePerGram);
    }

    public Task Reserve(Guid materialId, int grams, CancellationToken ct) =>
        Call(() => materials.Reserve(materialId, grams, ct));

    public Task Release(Guid materialId, int grams, CancellationToken ct) =>
        Call(() => materials.Release(materialId, grams, ct));

    public Task Consume(Guid materialId, int grams, CancellationToken ct) =>
        Call(() => materials.Consume(materialId, grams, ct));

    private static async Task<MaterialDto> Call(Func<Task<MaterialDto>> action)
    {
        try { return await action(); }
        catch (NotFoundException) { throw new DomainException("Вказаного матеріалу немає в каталозі."); }
    }
}
