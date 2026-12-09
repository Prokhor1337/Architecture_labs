using PrintStudio.Application.Common;
using PrintStudio.Domain.Common;
using PrintStudio.Domain.Materials;
namespace PrintStudio.Application.Materials;

public sealed class MaterialsService(IMaterialRepository materials, IUnitOfWork unitOfWork, IMaterialMapper mapper)
    : IMaterialCatalog, IMaterialStock
{
    public async Task<IReadOnlyList<MaterialDto>> List(CancellationToken ct = default) =>
        (await materials.ListAll(ct)).OrderBy(m => m.Kind).ThenBy(m => m.Color).Select(mapper.ToDto).ToArray();

    public async Task<MaterialDetailsDto> Get(Guid id, CancellationToken ct = default) => mapper.ToDetails(await Load(id, ct));

    public async Task<MaterialDetailsDto> Add(AddMaterialCommand command, CancellationToken ct = default)
    {
        if (!Enum.TryParse<MaterialKind>(command.Kind, true, out var kind) || !Enum.IsDefined(kind))
            throw new DomainException("Тип матеріалу: PLA, PETG, ABS або TPU.");
        var material = new Material(kind, command.Color, new Money(command.PricePerGram), command.StockGrams);
        materials.Add(material);
        await unitOfWork.Commit(ct);
        return mapper.ToDetails(material);
    }

    public async Task<StockLevelDto> Restock(Guid id, RestockCommand command, CancellationToken ct = default)
    {
        var material = await Load(id, ct);
        material.Restock(command.Grams);
        await unitOfWork.Commit(ct);
        return mapper.ToStockLevel(material);
    }

    public async Task<StockItem> Describe(Guid id, CancellationToken ct = default) => mapper.ToStockItem(await Load(id, ct));

    public async Task Reserve(Guid id, int grams, CancellationToken ct = default) => (await Load(id, ct)).Reserve(grams);

    public async Task Release(Guid id, int grams, CancellationToken ct = default) => (await Load(id, ct)).Release(grams);

    public async Task Consume(Guid id, int grams, CancellationToken ct = default) => (await Load(id, ct)).Consume(grams);

    private async Task<Material> Load(Guid id, CancellationToken ct) =>
        await materials.FindById(id, ct) ?? throw new NotFoundException("Матеріал не знайдено.");
}
