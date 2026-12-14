using FluentValidation;
using PrintStudio.Domain.Materials;
namespace PrintStudio.Application.Materials;

public sealed class AddMaterialCommandValidator : AbstractValidator<AddMaterialCommand>
{
    public AddMaterialCommandValidator()
    {
        RuleFor(x => x.Kind)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Вкажіть тип матеріалу.")
            .IsEnumName(typeof(MaterialKind), caseSensitive: false).WithMessage("Тип матеріалу: PLA, PETG, ABS або TPU.");

        RuleFor(x => x.Color)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Вкажіть колір.")
            .MaximumLength(Material.MaxColorLength).WithMessage($"Колір не може бути довшим за {Material.MaxColorLength} символів.");

        RuleFor(x => x.PricePerGram)
            .Cascade(CascadeMode.Stop)
            .GreaterThan(0).WithMessage("Ціна за грам має бути більшою за 0.")
            .LessThanOrEqualTo(Material.MaxPricePerGram).WithMessage($"Ціна за грам не може перевищувати {Material.MaxPricePerGram} грн.")
            .PrecisionScale(6, 2, ignoreTrailingZeros: true).WithMessage("Ціна вказується з точністю до копійок.");

        RuleFor(x => x.StockGrams)
            .Cascade(CascadeMode.Stop)
            .GreaterThanOrEqualTo(0).WithMessage("Початковий залишок не може бути від'ємним.");
    }
}

public sealed class RestockCommandValidator : AbstractValidator<RestockCommand>
{
    public const int MaxRestockGrams = 100_000;

    public RestockCommandValidator()
    {
        RuleFor(x => x.Grams)
            .Cascade(CascadeMode.Stop)
            .GreaterThan(0).WithMessage("Кількість поповнення має бути більшою за 0.")
            .LessThanOrEqualTo(MaxRestockGrams).WithMessage($"За один раз можна додати не більше {MaxRestockGrams} г.");
    }
}
