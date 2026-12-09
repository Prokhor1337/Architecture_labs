using Microsoft.EntityFrameworkCore;
using PrintStudio.Application.Materials;
using PrintStudio.Application.Orders;
using PrintStudio.Domain.Materials;
using PrintStudio.Domain.Orders;
namespace PrintStudio.Infrastructure.Persistence;

public sealed class EfMaterialRepository(PrintStudioDbContext db) : IMaterialRepository
{
    public async Task<Material?> FindById(Guid id, CancellationToken ct) => await db.Materials.FindAsync([id], ct);

    public async Task<IReadOnlyList<Material>> ListAll(CancellationToken ct) => await db.Materials.ToListAsync(ct);

    public void Add(Material material) => db.Materials.Add(material);
}

public sealed class EfPrintOrderRepository(PrintStudioDbContext db) : IPrintOrderRepository
{
    public async Task<PrintOrder?> FindById(Guid id, CancellationToken ct) =>
        await db.Orders.FirstOrDefaultAsync(o => o.Id == id, ct);

    public async Task<IReadOnlyList<PrintOrder>> ListAll(CancellationToken ct) => await db.Orders.ToListAsync(ct);

    public void Add(PrintOrder order) => db.Orders.Add(order);
}
