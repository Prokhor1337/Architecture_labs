using PrintStudio.Domain.Common;
namespace PrintStudio.Domain.Orders;

public sealed record Email
{
    public string Value { get; }

    public Email(string? value)
    {
        var v = value?.Trim().ToLowerInvariant() ?? "";
        var at = v.IndexOf('@');
        if (v.Length > 100 || at < 1 || at != v.LastIndexOf('@') || !v[(at + 1)..].Contains('.') || v.Contains(' '))
            throw new DomainException("Некоректна електронна пошта.");
        Value = v;
    }

    public override string ToString() => Value;
}
