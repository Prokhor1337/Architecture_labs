using PrintStudio.Domain.Orders;
namespace PrintStudio.Application.Orders;

public sealed record OrderItemRequest(string? ModelFile, Guid MaterialId, int GramsPerPiece, int Quantity);

public sealed record OrderLineDto(string ModelFile, Guid MaterialId, string Material, int GramsPerPiece,
    int Quantity, decimal PricePerGram, decimal MaterialCost);

public sealed record OrderDto(Guid Id, string Customer, string Status, DateTimeOffset PlacedAt,
    IReadOnlyList<OrderLineDto> Lines, int TotalGrams, decimal MaterialCost, decimal Discount,
    string? DiscountReason, decimal SetupCost, decimal Total);

public interface IOrderMapper
{
    OrderDto ToDto(PrintOrder order);
}

public sealed class OrderMapper : IOrderMapper
{
    public OrderDto ToDto(PrintOrder o) => new(o.Id, o.Customer.Value, o.Status.ToString(), o.PlacedAt,
        o.Lines.Select(l => new OrderLineDto(l.Model.Name, l.MaterialId, l.MaterialTitle, l.GramsPerPiece,
            l.Quantity, l.PricePerGram.Amount, l.MaterialCost.Amount)).ToArray(),
        o.TotalGrams, o.MaterialCost.Amount, o.Discount.Amount, o.AppliedDiscount?.Name,
        o.SetupCost.Amount, o.Total.Amount);
}
