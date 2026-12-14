namespace PrintStudio.Application.Materials;

public sealed record AddMaterialCommand(string? Kind, string? Color, decimal PricePerGram, int StockGrams);

public sealed record RestockCommand(int Grams);

public sealed record MaterialDto(Guid Id, string Kind, string Color, decimal PricePerGram, int AvailableGrams);

public sealed record MaterialDetailsDto(Guid Id, string Kind, string Color, decimal PricePerGram,
    int StockGrams, int ReservedGrams, int AvailableGrams);

public sealed record StockLevelDto(Guid Id, int StockGrams, int ReservedGrams, int AvailableGrams);

public sealed record StockItem(Guid Id, string Title, decimal PricePerGram, int AvailableGrams);
