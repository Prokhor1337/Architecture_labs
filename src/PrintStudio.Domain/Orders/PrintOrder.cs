using PrintStudio.Domain.Common;
namespace PrintStudio.Domain.Orders;

public sealed class PrintOrder : AggregateRoot
{
    public const int MaxLines = 10;
    public static readonly Money SetupFeePerLine = new(30m);

    private readonly List<OrderLine> _lines;

    public Email Customer { get; }
    public DateTimeOffset PlacedAt { get; }
    public OrderStatus Status { get; private set; }
    public AppliedDiscount? AppliedDiscount { get; }
    public IReadOnlyCollection<OrderLine> Lines => _lines.AsReadOnly();

    public int TotalGrams => _lines.Sum(l => l.TotalGrams);
    public Money MaterialCost => OrderLine.CostOf(_lines);
    public Money SetupCost => SetupFeePerLine * _lines.Count;
    public Money Discount => AppliedDiscount?.Amount ?? Money.Zero;
    public Money Total => MaterialCost - Discount + SetupCost;

    private PrintOrder()
    {
        Customer = null!;
        _lines = [];
    }

    private PrintOrder(Email customer, List<OrderLine> lines, DateTimeOffset placedAt, AppliedDiscount? discount)
    {
        Customer = customer;
        _lines = lines;
        PlacedAt = placedAt;
        AppliedDiscount = discount;
        Status = OrderStatus.Placed;
    }

    public static PrintOrder Place(Email customer, IEnumerable<OrderLine> lines, DateTimeOffset now,
        IEnumerable<IDiscountRule> discountRules)
    {
        ArgumentNullException.ThrowIfNull(customer);
        var list = lines.ToList();
        if (list.Count is 0 or > MaxLines)
            throw new DomainException($"Замовлення має містити від 1 до {MaxLines} позицій.");
        if (list.GroupBy(l => (l.Model.Name.ToLowerInvariant(), l.MaterialId)).Any(g => g.Count() > 1))
            throw new DomainException("Одна модель з тим самим матеріалом повторюється. Збільште кількість копій.");
        var best = discountRules
            .Select(rule => rule.Evaluate(list))
            .OfType<AppliedDiscount>()
            .MaxBy(d => d.Amount.Amount);
        var order = new PrintOrder(customer, list, now, best);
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
