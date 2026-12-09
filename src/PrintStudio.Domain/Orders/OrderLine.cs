using PrintStudio.Domain.Common;
namespace PrintStudio.Domain.Orders;

public sealed class OrderLine : Entity
{
    public const int MaxGramsPerPiece = 3000;
    public const int MaxQuantity = 50;

    public ModelFile Model { get; }
    public Guid MaterialId { get; }
    public string MaterialTitle { get; }
    public int GramsPerPiece { get; }
    public int Quantity { get; }
    public Money PricePerGram { get; }

    public int TotalGrams => GramsPerPiece * Quantity;
    public Money MaterialCost => PricePerGram * TotalGrams;

    public static Money CostOf(IEnumerable<OrderLine> lines) =>
        lines.Aggregate(Money.Zero, (sum, l) => sum + l.MaterialCost);

    private OrderLine()
    {
        Model = null!;
        MaterialTitle = "";
        PricePerGram = Money.Zero;
    }

    public OrderLine(ModelFile model, Guid materialId, string materialTitle, int gramsPerPiece, int quantity, Money pricePerGram)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(pricePerGram);
        if (materialId == Guid.Empty)
            throw new DomainException("Не вказано матеріал.");
        if (gramsPerPiece is < 1 or > MaxGramsPerPiece)
            throw new DomainException($"Вага однієї деталі: від 1 до {MaxGramsPerPiece} г.");
        if (quantity is < 1 or > MaxQuantity)
            throw new DomainException($"Кількість копій: від 1 до {MaxQuantity}.");
        Model = model;
        MaterialId = materialId;
        MaterialTitle = materialTitle;
        GramsPerPiece = gramsPerPiece;
        Quantity = quantity;
        PricePerGram = pricePerGram;
    }
}
