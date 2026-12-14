using PrintStudio.Application.Orders;
namespace PrintStudio.WebApi.Endpoints;

public static class OrdersEndpoints
{
    public static void MapOrders(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/orders");

        group.MapGet("/", (IOrderQueries queries, CancellationToken ct) => queries.List(ct));

        group.MapGet("/{id:guid}", (Guid id, IOrderQueries queries, CancellationToken ct) => queries.Get(id, ct));

        group.MapPost("/", async (CreateOrderCommand command, OrdersService service, CancellationToken ct) =>
        {
            var order = await service.Place(command, ct);
            return Results.Created($"/orders/{order.Id}", order);
        });

        group.MapPost("/{id:guid}/start", (Guid id, OrdersService service, CancellationToken ct) => service.StartPrinting(id, ct));
        group.MapPost("/{id:guid}/complete", (Guid id, OrdersService service, CancellationToken ct) => service.Complete(id, ct));
        group.MapPost("/{id:guid}/cancel", (Guid id, OrdersService service, CancellationToken ct) => service.Cancel(id, ct));
    }
}
