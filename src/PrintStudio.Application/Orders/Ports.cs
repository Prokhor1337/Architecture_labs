using PrintStudio.Domain.Orders;
namespace PrintStudio.Application.Orders;

public interface IPrintOrderRepository
{
    Task<PrintOrder?> Find(Guid id, CancellationToken ct);
    Task<IReadOnlyList<PrintOrder>> List(CancellationToken ct);
    Task Add(PrintOrder order, CancellationToken ct);
    Task Update(PrintOrder order, CancellationToken ct);
}

public sealed record FilamentOffer(Guid MaterialId, string Title, decimal PricePerGram);

public interface IFilamentSupply
{
    Task<FilamentOffer> Offer(Guid materialId, CancellationToken ct);
    Task Reserve(Guid materialId, int grams, CancellationToken ct);
    Task Release(Guid materialId, int grams, CancellationToken ct);
    Task Consume(Guid materialId, int grams, CancellationToken ct);
}
