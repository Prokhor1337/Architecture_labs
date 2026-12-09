using PrintStudio.Application.Materials;
namespace PrintStudio.WebApi.Endpoints;

public static class MaterialsEndpoints
{
    public static void MapMaterials(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/materials");

        group.MapGet("/", (IMaterialCatalog catalog, CancellationToken ct) => catalog.List(ct));

        group.MapGet("/{id:guid}", (Guid id, IMaterialCatalog catalog, CancellationToken ct) => catalog.Get(id, ct));

        group.MapPost("/", async (AddMaterialCommand command, IMaterialCatalog catalog, CancellationToken ct) =>
        {
            var created = await catalog.Add(command, ct);
            return Results.Created($"/materials/{created.Id}", created);
        });

        group.MapPost("/{id:guid}/restock", (Guid id, RestockCommand command, IMaterialCatalog catalog, CancellationToken ct) =>
            catalog.Restock(id, command, ct));
    }
}
