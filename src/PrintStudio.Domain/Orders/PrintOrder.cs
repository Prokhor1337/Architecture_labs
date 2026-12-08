using PrintStudio.Domain.Common;
namespace PrintStudio.Domain.Orders;

public sealed class PrintOrder : AggregateRoot
{
    public const int MaxLines = 10;
    public const int BulkThresholdGrams = 1000;
    public static readonly Money SetupFeePerLine = new(30m);
    public const decimal BulkDiscountRate = 0.10m;

    private readonly List<OrderLine> _lines;

    public Email Customer { get; }
    public DateTimeOffset PlacedAt { get; }
    public OrderStatus Status { get; private set; }
    public IReadOnlyCollection<OrderLine> Lines => _lines.AsReadOnly();

    public int TotalGrams => _lines.Sum(l => l.TotalGrams);
    public Money MaterialCost => _lines.Aggregate(Money.Zero, (sum, l) => sum + l.MaterialCost);
    public Money SetupCost => SetupFeePerLine * _lines.Count;
    public Money Discount => TotalGrams >= BulkThresholdGrams ? MaterialCost * BulkDiscountRate : Money.Zero;
    public Money Total => MaterialCost - Discount + SetupCost;

    private PrintOrder(Email customer, List<OrderLine> lines, DateTimeOffset placedAt)
    {
        Customer = customer;
        _lines = lines;
        PlacedAt = placedAt;
        Status = OrderStatus.Placed;
    }

    public static PrintOrder Place(Email customer, IEnumerable<OrderLine> lines, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(customer);
        var list = lines.ToList();
        if (list.Count is 0 or > MaxLines)
            throw new DomainException($"Замовлення має містити від 1 до {MaxLines} позицій.");
        if (list.GroupBy(l => (l.Model.Name.ToLowerInvariant(), l.MaterialId)).Any(g => g.Count() > 1))
            throw new DomainException("Одна модель з тим самим матеріалом повторюється. Збільште кількість копій.");
        var order = new PrintOrder(customer, list, now);
        order.Raise(new OrderPlaced(order.Id, customer.Value, order.Total.Amount));
        return order;
    }

    public IReadOnlyList<MaterialUsage> MaterialNeeds() =>
        _lines.GroupBy(l => l.MaterialId).Select(g => new MaterialUsage(g.Key, g.Sum(l => l.TotalGrams))).ToList();

    public void StartPrinting()
    {
        Move(OrderStatus.Placed, OrderStatus.Printing, "Друк можна почати лише для нового замовлення.");
        Raise(new OrderPrintingStarted(Id));
    }

    public void Complete()
    {
        Move(OrderStatus.Printing, OrderStatus.Completed, "Завершити можна лише замовлення, яке друкується.");
        Raise(new OrderCompleted(Id, Customer.Value, MaterialNeeds()));
    }

    public void Cancel()
    {
        Move(OrderStatus.Placed, OrderStatus.Cancelled, "Скасувати можна лише замовлення, друк якого ще не почався.");
        Raise(new OrderCancelled(Id, Customer.Value, MaterialNeeds()));
    }

    private void Move(OrderStatus from, OrderStatus to, string error)
    {
        if (Status != from)
            throw new DomainException(error);
        Status = to;
    }
}
