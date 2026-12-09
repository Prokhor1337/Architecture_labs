using PrintStudio.Domain.Materials;
namespace PrintStudio.Application.Materials;

public interface IMaterialRepository
{
    Task<Material?> FindById(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Material>> ListAll(CancellationToken ct);
    void Add(Material material);
}
