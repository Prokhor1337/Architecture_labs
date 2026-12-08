using PrintStudio.Domain.Common;
using PrintStudio.Domain.Orders;
namespace PrintStudio.Application.Orders;

public sealed class OrderLineFactory(IFilamentPricing pricing)
{
    public async Task<IReadOnlyList<OrderLine>> Create(IReadOnlyList<OrderItemRequest>? items, CancellationToken ct)
    {
        var lines = new List<OrderLine>();
        foreach (var item in items ?? [])
        {
            var offer = await pricing.Offer(item.MaterialId, ct);
            lines.Add(new OrderLine(new ModelFile(item.ModelFile), offer.MaterialId, offer.Title,
                item.GramsPerPiece, item.Quantity, new Money(offer.PricePerGram)));
        }
        return lines;
    }
}
