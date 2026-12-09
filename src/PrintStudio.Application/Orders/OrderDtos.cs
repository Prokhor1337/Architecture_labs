namespace PrintStudio.Application.Orders;

public sealed record CreateOrderItem(string? ModelFile, Guid MaterialId, int GramsPerPiece, int Quantity);

public sealed record CreateOrderCommand(string? Customer, IReadOnlyList<CreateOrderItem>? Items);

public sealed record OrderLineDto(string ModelFile, string Material, int GramsPerPiece, int Quantity,
    decimal PricePerGram, decimal Cost);

public sealed record OrderDetailsDto(Guid Id, string Customer, string Status, DateTimeOffset PlacedAt,
    IReadOnlyList<OrderLineDto> Lines, int TotalGrams, decimal MaterialCost, decimal Discount,
    string? DiscountReason, decimal SetupCost, decimal Total);

public sealed record OrderSummaryDto(Guid Id, string Customer, string Status, DateTimeOffset PlacedAt,
    int Positions, decimal Total);

public sealed record OrderStatusDto(Guid Id, string Status);
