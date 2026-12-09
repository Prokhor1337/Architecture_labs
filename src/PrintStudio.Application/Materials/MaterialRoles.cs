namespace PrintStudio.Application.Materials;

public interface IMaterialCatalog
{
    Task<IReadOnlyList<MaterialDto>> List(CancellationToken ct = default);
    Task<MaterialDetailsDto> Get(Guid id, CancellationToken ct = default);
    Task<MaterialDetailsDto> Add(AddMaterialCommand command, CancellationToken ct = default);
    Task<StockLevelDto> Restock(Guid id, RestockCommand command, CancellationToken ct = default);
}

public interface IMaterialStock
{
    Task<StockItem> Describe(Guid id, CancellationToken ct = default);
    Task Reserve(Guid id, int grams, CancellationToken ct = default);
    Task Release(Guid id, int grams, CancellationToken ct = default);
    Task Consume(Guid id, int grams, CancellationToken ct = default);
}
