using PrintStudio.Application.Notifications;
using PrintStudio.Application.Production;
using PrintStudio.Infrastructure;
using PrintStudio.Infrastructure.Caching;
using PrintStudio.Infrastructure.Persistence;
using PrintStudio.WebApi.Endpoints;
using PrintStudio.WebApi.Validation;

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseDefaultServiceProvider(options =>
{
    options.ValidateScopes = true;
    options.ValidateOnBuild = true;
});
builder.Services.AddPrintStudio(builder.Configuration);

var app = builder.Build();
await app.Services.EnsurePrintStudioDatabase();

app.UseMiddleware<ErrorHandlingMiddleware>();
app.MapGet("/", () => Results.Text("PrintStudio API: /materials, /orders, /queue, /notifications"));
var api = app.MapGroup("").AddEndpointFilterFactory(ValidationFilter.Create);
api.MapMaterials();
api.MapOrders();
app.MapGet("/queue", (IPrintQueueReader queue, CancellationToken ct) => queue.List(ct));
app.MapGet("/notifications", (INotificationJournal journal) => journal.Recent(20));
app.MapGet("/cache/stats", (CacheStatistics stats) => new { stats.Hits, stats.Misses, stats.Failures, stats.Removals });

app.Run();
