using PrintStudio.Application.Common;
using PrintStudio.Application.Materials;
using PrintStudio.Application.Orders;
using PrintStudio.Infrastructure;
using PrintStudio.Infrastructure.Integration;
using PrintStudio.Infrastructure.Persistence;
using PrintStudio.WebApi.Endpoints;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddSingleton<IMaterialRepository, InMemoryMaterialRepository>();
builder.Services.AddSingleton<IPrintOrderRepository, InMemoryPrintOrderRepository>();
builder.Services.AddScoped<MaterialsService>();
builder.Services.AddScoped<IFilamentSupply, FilamentSupplyAdapter>();
builder.Services.AddScoped<OrdersService>();

var app = builder.Build();

app.UseMiddleware<ErrorHandlingMiddleware>();
app.MapGet("/", () => Results.Text("PrintStudio API: /materials, /orders"));
app.MapMaterials();
app.MapOrders();

app.Run();
