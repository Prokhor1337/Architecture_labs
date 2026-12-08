using PrintStudio.Application.Orders;
namespace PrintStudio.WebApi.Endpoints;

public sealed record PlaceOrderRequest(string? Customer, List<OrderItemRequest>? Items);

public static class OrdersEndpoints
{
    public static void MapOrders(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/orders");

        group.MapGet("/", (OrdersService service, CancellationToken ct) => service.List(ct));

        group.MapGet("/{id:guid}", (Guid id, OrdersService service, CancellationToken ct) => service.Get(id, ct));

        group.MapPost("/", async (PlaceOrderRequest body, OrdersService service, CancellationToken ct) =>
        {
            var order = await service.Place(body.Customer, body.Items, ct);
            return Results.Created($"/orders/{order.Id}", order);
        });

        group.MapPost("/{id:guid}/start", (Guid id, OrdersService service, CancellationToken ct) => service.StartPrinting(id, ct));
        group.MapPost("/{id:guid}/complete", (Guid id, OrdersService service, CancellationToken ct) => service.Complete(id, ct));
        group.MapPost("/{id:guid}/cancel", (Guid id, OrdersService service, CancellationToken ct) => service.Cancel(id, ct));
    }
}
