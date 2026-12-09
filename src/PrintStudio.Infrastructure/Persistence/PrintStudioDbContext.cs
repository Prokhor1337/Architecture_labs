using Microsoft.EntityFrameworkCore;
using PrintStudio.Domain.Materials;
using PrintStudio.Domain.Orders;
using PrintStudio.Infrastructure.Production;
namespace PrintStudio.Infrastructure.Persistence;

public sealed class PrintStudioDbContext(DbContextOptions<PrintStudioDbContext> options) : DbContext(options)
{
    public DbSet<Material> Materials => Set<Material>();
    public DbSet<PrintOrder> Orders => Set<PrintOrder>();
    public DbSet<PrintQueueEntry> PrintQueue => Set<PrintQueueEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PrintStudioDbContext).Assembly);
}
