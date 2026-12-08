namespace PrintStudio.Application.Materials;

public interface IMaterialCatalog
{
    Task<IReadOnlyList<MaterialDto>> List(CancellationToken ct = default);
    Task<MaterialDto> Get(Guid id, CancellationToken ct = default);
    Task<MaterialDto> Add(string? kind, string? color, decimal pricePerGram, int stockGrams, CancellationToken ct = default);
    Task<MaterialDto> Restock(Guid id, int grams, CancellationToken ct = default);
}

public interface IMaterialStock
{
    Task<MaterialDto> Get(Guid id, CancellationToken ct = default);
    Task<MaterialDto> Reserve(Guid id, int grams, CancellationToken ct = default);
    Task<MaterialDto> Release(Guid id, int grams, CancellationToken ct = default);
    Task<MaterialDto> Consume(Guid id, int grams, CancellationToken ct = default);
}
