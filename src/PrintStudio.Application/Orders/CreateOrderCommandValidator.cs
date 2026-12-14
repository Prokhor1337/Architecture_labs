using FluentValidation;
using PrintStudio.Domain.Orders;
namespace PrintStudio.Application.Orders;

public sealed class CreateOrderItemValidator : AbstractValidator<CreateOrderItem>
{
    public CreateOrderItemValidator()
    {
        RuleFor(x => x.ModelFile)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Вкажіть файл моделі.")
            .Length(5, 100).WithMessage("Назва файлу моделі має містити від 5 до 100 символів.")
            .Must(HaveSupportedExtension).WithMessage("Підтримуються лише файли .stl, .3mf та .obj.");

        RuleFor(x => x.MaterialId)
            .NotEmpty().WithMessage("Вкажіть матеріал.");

        RuleFor(x => x.GramsPerPiece)
            .InclusiveBetween(1, OrderLine.MaxGramsPerPiece)
            .WithMessage($"Вага однієї деталі має бути від 1 до {OrderLine.MaxGramsPerPiece} г.");

        RuleFor(x => x.Quantity)
            .InclusiveBetween(1, OrderLine.MaxQuantity)
            .WithMessage($"Кількість копій має бути від 1 до {OrderLine.MaxQuantity}.");
    }

    private static bool HaveSupportedExtension(string? file) =>
        file is not null && ModelFile.AllowedExtensions.Contains(Path.GetExtension(file.Trim()).ToLowerInvariant());
}

public sealed class CreateOrderCommandValidator : AbstractValidator<CreateOrderCommand>
{
    public CreateOrderCommandValidator(IFilamentAvailability availability)
    {
        RuleFor(x => x.Customer)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Вкажіть електронну пошту клієнта.")
            .MaximumLength(100).WithMessage("Електронна пошта не може бути довшою за 100 символів.")
            .EmailAddress().WithMessage("Електронна пошта має некоректний формат.");

        RuleFor(x => x.Items)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Замовлення має містити хоча б одну позицію.")
            .Must(items => items!.Count <= PrintOrder.MaxLines)
            .WithMessage($"Замовлення може містити не більше {PrintOrder.MaxLines} позицій.");

        RuleForEach(x => x.Items).SetValidator(new CreateOrderItemValidator());

        RuleFor(x => x.Items)
            .Must(NotRepeatModelWithSameMaterial)
            .WithMessage("Одна модель з тим самим матеріалом повторюється. Збільште кількість копій замість повтору.")
            .When(x => x.Items is { Count: > 0 });

        RuleFor(x => x.Items)
            .CustomAsync(async (items, context, ct) =>
            {
                var needs = new Dictionary<Guid, int>();
                for (var i = 0; i < items!.Count; i++)
                {
                    var item = items[i];
                    if (item.MaterialId == Guid.Empty)
                        continue;
                    if (!needs.ContainsKey(item.MaterialId) && await availability.Find(item.MaterialId, ct) is null)
                    {
                        context.AddFailure($"Items[{i}].MaterialId", "Такого матеріалу немає в каталозі.");
                        continue;
                    }
                    needs[item.MaterialId] = needs.GetValueOrDefault(item.MaterialId) + item.GramsPerPiece * item.Quantity;
                }

                foreach (var (materialId, grams) in needs)
                {
                    var stock = await availability.Find(materialId, ct);
                    if (stock is not null && stock.AvailableGrams < grams)
                        context.AddFailure("Items", $"Недостатньо {stock.Title}: доступно {stock.AvailableGrams} г, замовлення потребує {grams} г.");
                }
            })
            .When(x => x.Items is { Count: > 0 } && x.Items.All(i => i.GramsPerPiece > 0 && i.Quantity > 0));
    }

    private static bool NotRepeatModelWithSameMaterial(IReadOnlyList<CreateOrderItem>? items) =>
        items!.GroupBy(i => ((i.ModelFile ?? "").Trim().ToLowerInvariant(), i.MaterialId)).All(g => g.Count() == 1);
}
