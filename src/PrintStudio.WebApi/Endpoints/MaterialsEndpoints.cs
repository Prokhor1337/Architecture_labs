using PrintStudio.Application.Materials;
namespace PrintStudio.WebApi.Endpoints;

public sealed record AddMaterialRequest(string? Kind, string? Color, decimal PricePerGram, int StockGrams);
public sealed record RestockRequest(int Grams);

public static class MaterialsEndpoints
{
    public static void MapMaterials(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/materials");

        group.MapGet("/", (MaterialsService service, CancellationToken ct) => service.List(ct));

        group.MapGet("/{id:guid}", (Guid id, MaterialsService service, CancellationToken ct) => service.Get(id, ct));

        group.MapPost("/", async (AddMaterialRequest body, MaterialsService service, CancellationToken ct) =>
        {
            var created = await service.Add(body.Kind, body.Color, body.PricePerGram, body.StockGrams, ct);
            return Results.Created($"/materials/{created.Id}", created);
        });

        group.MapPost("/{id:guid}/restock", (Guid id, RestockRequest body, MaterialsService service, CancellationToken ct) =>
            service.Restock(id, body.Grams, ct));
    }
}
