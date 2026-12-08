using PrintStudio.Application.Common;
using PrintStudio.Application.Common.Events;
using PrintStudio.Domain.Common;
using PrintStudio.Domain.Materials;
namespace PrintStudio.Application.Materials;

public sealed record MaterialDto(Guid Id, string Kind, string Color, decimal PricePerGram,
    int StockGrams, int ReservedGrams, int AvailableGrams);

public sealed class MaterialsService(IMaterialRepository materials, IDomainEventPublisher events)
    : IMaterialCatalog, IMaterialStock
{
    public async Task<IReadOnlyList<MaterialDto>> List(CancellationToken ct = default) =>
        (await materials.List(ct)).OrderBy(m => m.Kind).ThenBy(m => m.Color).Select(ToDto).ToArray();

    public async Task<MaterialDto> Get(Guid id, CancellationToken ct = default) => ToDto(await Load(id, ct));

    public async Task<MaterialDto> Add(string? kind, string? color, decimal pricePerGram, int stockGrams,
        CancellationToken ct = default)
    {
        if (!Enum.TryParse<MaterialKind>(kind, true, out var parsed) || !Enum.IsDefined(parsed))
            throw new DomainException("Тип матеріалу: PLA, PETG, ABS або TPU.");
        var material = new Material(parsed, color, new Money(pricePerGram), stockGrams);
        await materials.Add(material, ct);
        return ToDto(material);
    }

    public Task<MaterialDto> Restock(Guid id, int grams, CancellationToken ct = default) =>
        Change(id, m => m.Restock(grams), ct);

    public Task<MaterialDto> Reserve(Guid id, int grams, CancellationToken ct = default) =>
        Change(id, m => m.Reserve(grams), ct);

    public Task<MaterialDto> Release(Guid id, int grams, CancellationToken ct = default) =>
        Change(id, m => m.Release(grams), ct);

    public Task<MaterialDto> Consume(Guid id, int grams, CancellationToken ct = default) =>
        Change(id, m => m.Consume(grams), ct);

    private async Task<MaterialDto> Change(Guid id, Action<Material> action, CancellationToken ct)
    {
        var material = await Load(id, ct);
        action(material);
        await materials.Update(material, ct);
        await events.Publish(material.DequeueEvents(), ct);
        return ToDto(material);
    }

    private async Task<Material> Load(Guid id, CancellationToken ct) =>
        await materials.Find(id, ct) ?? throw new NotFoundException("Матеріал не знайдено.");

    private static MaterialDto ToDto(Material m) => new(m.Id, m.Kind.ToString(), m.Color,
        m.PricePerGram.Amount, m.StockGrams, m.ReservedGrams, m.AvailableGrams);
}
