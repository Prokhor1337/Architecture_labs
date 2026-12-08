namespace PrintStudio.Domain.Common;

public sealed record Money
{
    public static readonly Money Zero = new(0m);

    public decimal Amount { get; }

    public Money(decimal amount)
    {
        if (amount < 0)
            throw new DomainException("Сума не може бути від'ємною.");
        Amount = Math.Round(amount, 2, MidpointRounding.AwayFromZero);
    }

    public static Money operator +(Money a, Money b) => new(a.Amount + b.Amount);
    public static Money operator -(Money a, Money b) => new(a.Amount - b.Amount);
    public static Money operator *(Money a, decimal k) => new(a.Amount * k);

    public override string ToString() => $"{Amount:0.00} грн";
}
