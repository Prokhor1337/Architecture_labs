using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using PrintStudio.Domain.Common;
using PrintStudio.Domain.Orders;
namespace PrintStudio.Infrastructure.Persistence.Configurations;

internal static class Converters
{
    public static readonly ValueConverter<Money, decimal> Money = new(m => m.Amount, v => new Money(v));
    public static readonly ValueConverter<Email, string> Email = new(e => e.Value, v => new Email(v));
    public static readonly ValueConverter<ModelFile, string> ModelFile = new(f => f.Name, v => new ModelFile(v));
}
