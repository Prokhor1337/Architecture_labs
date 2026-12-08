using PrintStudio.Domain.Common;
namespace PrintStudio.Domain.Orders;

public sealed record MaterialUsage(Guid MaterialId, int Grams);

public sealed record OrderPlaced(Guid OrderId, string Customer, decimal Total) : IDomainEvent;

public sealed record OrderPrintingStarted(Guid OrderId) : IDomainEvent;

public sealed record OrderCompleted(Guid OrderId, string Customer, IReadOnlyList<MaterialUsage> Materials) : IDomainEvent;

public sealed record OrderCancelled(Guid OrderId, string Customer, IReadOnlyList<MaterialUsage> Materials) : IDomainEvent;
