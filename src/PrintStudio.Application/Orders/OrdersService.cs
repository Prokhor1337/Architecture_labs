using PrintStudio.Application.Common;
using PrintStudio.Domain.Common;
using PrintStudio.Domain.Orders;
namespace PrintStudio.Application.Orders;

public sealed record OrderItemRequest(string? ModelFile, Guid MaterialId, int GramsPerPiece, int Quantity);

public sealed record OrderLineDto(string ModelFile, Guid MaterialId, string Material, int GramsPerPiece,
    int Quantity, decimal PricePerGram, decimal MaterialCost);

public sealed record OrderDto(Guid Id, string Customer, string Status, DateTimeOffset PlacedAt,
    IReadOnlyList<OrderLineDto> Lines, int TotalGrams, decimal MaterialCost, decimal Discount,
    decimal SetupCost, decimal Total);

public sealed class OrdersService(IPrintOrderRepository orders, IFilamentSupply filament, IClock clock)
{
    public async Task<IReadOnlyList<OrderDto>> List(CancellationToken ct = default)
    {
        var all = await orders.List(ct);
        var result = new List<OrderDto>();
        foreach (var order in all.OrderByDescending(o => o.PlacedAt))
            result.Add(await ToDto(order, ct));
        return result;
    }

    public async Task<OrderDto> Get(Guid id, CancellationToken ct = default) => await ToDto(await Load(id, ct), ct);

    public async Task<OrderDto> Place(string? customer, IReadOnlyList<OrderItemRequest>? items, CancellationToken ct = default)
    {
        var lines = new List<OrderLine>();
        foreach (var item in items ?? [])
        {
            var offer = await filament.Offer(item.MaterialId, ct);
            lines.Add(new OrderLine(new ModelFile(item.ModelFile), item.MaterialId, item.GramsPerPiece,
                item.Quantity, new Money(offer.PricePerGram)));
        }
        var order = PrintOrder.Place(new Email(customer), lines, clock.Now);

        var reserved = new List<(Guid MaterialId, int Grams)>();
        try
        {
            foreach (var need in order.MaterialNeeds())
            {
                await filament.Reserve(need.MaterialId, need.Grams, ct);
                reserved.Add(need);
            }
        }
        catch (DomainException)
        {
            foreach (var r in reserved)
                await filament.Release(r.MaterialId, r.Grams, ct);
            throw;
        }

        await orders.Add(order, ct);
        return await ToDto(order, ct);
    }

    public Task<OrderDto> StartPrinting(Guid id, CancellationToken ct = default) =>
        Change(id, o => o.StartPrinting(), null, ct);

    public Task<OrderDto> Complete(Guid id, CancellationToken ct = default) =>
        Change(id, o => o.Complete(), filament.Consume, ct);

    public Task<OrderDto> Cancel(Guid id, CancellationToken ct = default) =>
        Change(id, o => o.Cancel(), filament.Release, ct);

    private async Task<OrderDto> Change(Guid id, Action<PrintOrder> action,
        Func<Guid, int, CancellationToken, Task>? afterwards, CancellationToken ct)
    {
        var order = await Load(id, ct);
        action(order);
        await orders.Update(order, ct);
        if (afterwards is not null)
            foreach (var need in order.MaterialNeeds())
                await afterwards(need.MaterialId, need.Grams, ct);
        return await ToDto(order, ct);
    }

    private async Task<PrintOrder> Load(Guid id, CancellationToken ct) =>
        await orders.Find(id, ct) ?? throw new NotFoundException("Замовлення не знайдено.");

    private async Task<OrderDto> ToDto(PrintOrder o, CancellationToken ct)
    {
        var lines = new List<OrderLineDto>();
        foreach (var l in o.Lines)
        {
            var title = (await filament.Offer(l.MaterialId, ct)).Title;
            lines.Add(new OrderLineDto(l.Model.Name, l.MaterialId, title, l.GramsPerPiece, l.Quantity,
                l.PricePerGram.Amount, l.MaterialCost.Amount));
        }
        return new OrderDto(o.Id, o.Customer.Value, o.Status.ToString(), o.PlacedAt, lines, o.TotalGrams,
            o.MaterialCost.Amount, o.Discount.Amount, o.SetupCost.Amount, o.Total.Amount);
    }
}
