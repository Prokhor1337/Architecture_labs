using PrintStudio.Domain.Common;
namespace PrintStudio.Domain.Orders;

public sealed record AppliedDiscount(string Name, Money Amount);

public interface IDiscountRule
{
    AppliedDiscount? Evaluate(IReadOnlyCollection<OrderLine> lines);
}

public sealed class BulkWeightDiscount : IDiscountRule
{
    public const int ThresholdGrams = 1000;
    public const decimal Rate = 0.10m;

    public AppliedDiscount? Evaluate(IReadOnlyCollection<OrderLine> lines) =>
        lines.Sum(l => l.TotalGrams) >= ThresholdGrams
            ? new AppliedDiscount("Знижка 10% від 1000 г", OrderLine.CostOf(lines) * Rate)
            : null;
}

public sealed class BatchSizeDiscount : IDiscountRule
{
    public const int ThresholdPieces = 20;
    public const decimal Rate = 0.05m;

    public AppliedDiscount? Evaluate(IReadOnlyCollection<OrderLine> lines) =>
        lines.Sum(l => l.Quantity) >= ThresholdPieces
            ? new AppliedDiscount("Знижка 5% від 20 деталей", OrderLine.CostOf(lines) * Rate)
            : null;
}
