using PrintStudio.Domain.Common;
namespace PrintStudio.Domain.Materials;

public sealed record MaterialRunningLow(Guid MaterialId, string Title, int AvailableGrams) : IDomainEvent;
