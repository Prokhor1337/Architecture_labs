using PrintStudio.Application.Materials;
using PrintStudio.Application.Orders;
using PrintStudio.Domain.Materials;
using PrintStudio.Domain.Orders;
namespace PrintStudio.Infrastructure.Persistence;

public sealed class InMemoryMaterialRepository : InMemoryStore<Material>, IMaterialRepository;

public sealed class InMemoryPrintOrderRepository : InMemoryStore<PrintOrder>, IPrintOrderRepository;
