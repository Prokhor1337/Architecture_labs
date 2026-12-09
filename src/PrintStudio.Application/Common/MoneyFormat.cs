using PrintStudio.Domain.Common;
namespace PrintStudio.Application.Common;

internal static class MoneyFormat
{
    public static decimal ToDtoAmount(this Money money) => decimal.Round(money.Amount, 2) + 0.00m;
}
