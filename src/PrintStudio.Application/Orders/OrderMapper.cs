using PrintStudio.Application.Common;
using PrintStudio.Domain.Orders;
namespace PrintStudio.Application.Orders;

public interface IOrderMapper
{
    OrderDetailsDto ToDetails(PrintOrder order);
    OrderSummaryDto ToSummary(PrintOrder order);
    OrderStatusDto ToStatus(PrintOrder order);
}

public sealed class OrderMapper : IOrderMapper
{
    public OrderDetailsDto ToDetails(PrintOrder o) => new(
        o.Id,
        o.Customer.Value,
        o.Status.ToString(),
        o.PlacedAt,
        o.Lines.Select(ToLine).ToArray(),
        o.TotalGrams,
        o.MaterialCost.ToDtoAmount(),
        o.Discount.ToDtoAmount(),
        o.AppliedDiscount?.Name,
        o.SetupCost.ToDtoAmount(),
        o.Total.ToDtoAmount());

    public OrderSummaryDto ToSummary(PrintOrder o) =>
        new(o.Id, o.Customer.Value, o.Status.ToString(), o.PlacedAt, o.Lines.Count, o.Total.ToDtoAmount());

    public OrderStatusDto ToStatus(PrintOrder o) => new(o.Id, o.Status.ToString());

    private static OrderLineDto ToLine(OrderLine l) => new(l.Model.Name, l.MaterialTitle, l.GramsPerPiece,
        l.Quantity, l.PricePerGram.ToDtoAmount(), l.MaterialCost.ToDtoAmount());
}
