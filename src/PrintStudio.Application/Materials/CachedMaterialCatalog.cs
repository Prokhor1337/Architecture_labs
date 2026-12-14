using PrintStudio.Application.Common.Caching;
namespace PrintStudio.Application.Materials;

public static class MaterialCacheKeys
{
    public const string Catalog = "materials:catalog";
}

public sealed class CachedMaterialCatalog(MaterialsService inner, IReadCache cache, CachingOptions options) : IMaterialCatalog
{
    public async Task<IReadOnlyList<MaterialDto>> List(CancellationToken ct = default)
    {
        if (await cache.Get<MaterialDto[]>(MaterialCacheKeys.Catalog, ct) is { } cached)
            return cached;
        var catalog = (await inner.List(ct)).ToArray();
        await cache.Set(MaterialCacheKeys.Catalog, catalog, TimeSpan.FromSeconds(options.MaterialCatalogTtlSeconds), ct);
        return catalog;
    }

    public Task<MaterialDetailsDto> Get(Guid id, CancellationToken ct = default) => inner.Get(id, ct);

    public Task<MaterialDetailsDto> Add(AddMaterialCommand command, CancellationToken ct = default) => inner.Add(command, ct);

    public Task<StockLevelDto> Restock(Guid id, RestockCommand command, CancellationToken ct = default) => inner.Restock(id, command, ct);
}
