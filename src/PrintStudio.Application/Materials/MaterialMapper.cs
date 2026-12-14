using PrintStudio.Application.Common;
using PrintStudio.Domain.Materials;
namespace PrintStudio.Application.Materials;

public interface IMaterialMapper
{
    MaterialDto ToDto(Material material);
    MaterialDetailsDto ToDetails(Material material);
    StockLevelDto ToStockLevel(Material material);
    StockItem ToStockItem(Material material);
}

public sealed class MaterialMapper : IMaterialMapper
{
    public MaterialDto ToDto(Material m) =>
        new(m.Id, m.Kind.ToString(), m.Color, m.PricePerGram.ToDtoAmount(), m.AvailableGrams);

    public MaterialDetailsDto ToDetails(Material m) => new(m.Id, m.Kind.ToString(), m.Color,
        m.PricePerGram.ToDtoAmount(), m.StockGrams, m.ReservedGrams, m.AvailableGrams);

    public StockLevelDto ToStockLevel(Material m) => new(m.Id, m.StockGrams, m.ReservedGrams, m.AvailableGrams);

    public StockItem ToStockItem(Material m) => new(m.Id, m.Title, m.PricePerGram.Amount, m.AvailableGrams);
}
