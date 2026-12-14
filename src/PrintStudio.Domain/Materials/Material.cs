using PrintStudio.Domain.Common;
namespace PrintStudio.Domain.Materials;

public sealed class Material : AggregateRoot
{
    public const int LowStockGrams = 200;
    public const int MaxColorLength = 30;
    public const decimal MaxPricePerGram = 50m;

    public MaterialKind Kind { get; }
    public string Color { get; }
    public Money PricePerGram { get; }
    public int StockGrams { get; private set; }
    public int ReservedGrams { get; private set; }
    public int AvailableGrams => StockGrams - ReservedGrams;
    public string Title => $"{Kind} {Color}";

    private Material()
    {
        Color = "";
        PricePerGram = Money.Zero;
    }

    public Material(MaterialKind kind, string? color, Money pricePerGram, int stockGrams)
    {
        var trimmed = color?.Trim() ?? "";
        if (trimmed.Length is < 1 or > MaxColorLength)
            throw new DomainException($"Колір матеріалу: від 1 до {MaxColorLength} символів.");
        if (pricePerGram.Amount is <= 0 or > MaxPricePerGram)
            throw new DomainException("Ціна за грам має бути більшою за 0 і не більшою за 50 грн.");
        if (stockGrams < 0)
            throw new DomainException("Залишок не може бути від'ємним.");
        Kind = kind;
        Color = trimmed;
        PricePerGram = pricePerGram;
        StockGrams = stockGrams;
    }

    public void Restock(int grams)
    {
        RequirePositive(grams);
        StockGrams += grams;
    }

    public void Reserve(int grams)
    {
        RequirePositive(grams);
        if (grams > AvailableGrams)
            throw new DomainException($"Недостатньо матеріалу {Title}: доступно {AvailableGrams} г, потрібно {grams} г.");
        var before = AvailableGrams;
        ReservedGrams += grams;
        if (before >= LowStockGrams && AvailableGrams < LowStockGrams)
            Raise(new MaterialRunningLow(Id, Title, AvailableGrams));
    }

    public void Release(int grams)
    {
        RequirePositive(grams);
        if (grams > ReservedGrams)
            throw new DomainException("Не можна зняти резерв, більший за зарезервований.");
        ReservedGrams -= grams;
    }

    public void Consume(int grams)
    {
        Release(grams);
        StockGrams -= grams;
    }

    private static void RequirePositive(int grams)
    {
        if (grams <= 0)
            throw new DomainException("Кількість матеріалу має бути додатною.");
    }
}
