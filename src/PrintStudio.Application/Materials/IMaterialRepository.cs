using PrintStudio.Domain.Materials;
namespace PrintStudio.Application.Materials;

public interface IMaterialRepository
{
    Task<Material?> Find(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Material>> List(CancellationToken ct);
    Task Add(Material material, CancellationToken ct);
    Task Update(Material material, CancellationToken ct);
}
