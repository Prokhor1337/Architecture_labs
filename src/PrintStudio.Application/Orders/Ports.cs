using PrintStudio.Domain.Orders;
namespace PrintStudio.Application.Orders;

public interface IPrintOrderRepository
{
    Task<PrintOrder?> FindById(Guid id, CancellationToken ct);
    Task<IReadOnlyList<PrintOrder>> ListAll(CancellationToken ct);
    void Add(PrintOrder order);
}

public sealed record FilamentOffer(Guid MaterialId, string Title, decimal PricePerGram);

public interface IFilamentPricing
{
    Task<FilamentOffer> Offer(Guid materialId, CancellationToken ct);
}

public interface IFilamentReservation
{
    Task Reserve(Guid materialId, int grams, CancellationToken ct);
    Task Release(Guid materialId, int grams, CancellationToken ct);
}

public sealed record FilamentStock(string Title, int AvailableGrams);

public interface IFilamentAvailability
{
    Task<FilamentStock?> Find(Guid materialId, CancellationToken ct);
}
