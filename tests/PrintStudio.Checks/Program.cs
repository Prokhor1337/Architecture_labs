using PrintStudio.Application.Common;
using PrintStudio.Application.Materials;
using PrintStudio.Application.Orders;
using PrintStudio.Domain.Common;
using PrintStudio.Domain.Materials;
using PrintStudio.Domain.Orders;
using System.Globalization;
using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PrintStudio.Application.Notifications;
using PrintStudio.Application.Production;
using PrintStudio.Infrastructure;
using PrintStudio.Application.Common.Caching;
using PrintStudio.Infrastructure.Caching;
using PrintStudio.Infrastructure.Events;
using PrintStudio.Infrastructure.Persistence;

var passed = 0;

void Check(bool condition, string name)
{
    if (!condition) throw new Exception($"FAIL: {name}");
    Console.WriteLine($"PASS: {name}");
    passed++;
}

void Rejects(Action action, string name)
{
    try { action(); }
    catch (DomainException) { Check(true, name); return; }
    throw new Exception($"FAIL: {name}: operation was accepted");
}

bool Throws(Action action)
{
    try { action(); return false; }
    catch (DomainException) { return true; }
}

async Task RejectsAsync(Func<Task> action, string name)
{
    try { await action(); }
    catch (DomainException) { Check(true, name); return; }
    throw new Exception($"FAIL: {name}: operation was accepted");
}

var now = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.FromHours(2));
var price = new Money(1.2m);

Check(new Money(2.005m).Amount == 2.01m, "Money rounded to kopecks");
Rejects(() => new Money(-1m), "Negative money rejected");
Check(new ModelFile(" gear.STL ").Name == "gear.STL", "Model file trimmed, extension case ignored");
Rejects(() => new ModelFile("gear.png"), "Unsupported model format rejected");
Rejects(() => new Email("client.at.mail"), "Invalid email rejected");

var pla = new Material(MaterialKind.PLA, "Black", price, 500);
pla.Reserve(400);
Rejects(() => pla.Reserve(200), "Reservation over available stock rejected");
pla.Consume(400);
Check(pla.StockGrams == 100 && pla.ReservedGrams == 0, "Consumption removes reserve and stock");

var customer = new Email("Client@Mail.com");
OrderLine Line(string file, int grams, int qty) => new(new ModelFile(file), pla.Id, "PLA Black", grams, qty, price);
IDiscountRule[] rules = [new BulkWeightDiscount(), new BatchSizeDiscount()];

Rejects(() => PrintOrder.Place(customer, [], now, rules), "Empty order rejected");
Rejects(() => PrintOrder.Place(customer, [Line("a.stl", 10, 1), Line("A.stl", 10, 2)], now, rules), "Duplicate line rejected");
Rejects(() => Line("a.stl", 0, 1), "Zero weight rejected");

var small = PrintOrder.Place(customer, [Line("cube.stl", 50, 2)], now, rules);
Check(small.Total.Amount == 150m, "Price: 100 g x 1.20 + 30 setup = 150.00");
var many = PrintOrder.Place(customer, [Line("bolt.stl", 10, 25)], now, rules);
Check(many.Discount.Amount == 15m && many.AppliedDiscount!.Name.Contains("20"), "Batch discount 5 percent from 20 pieces");
var both = PrintOrder.Place(customer, [Line("tile.stl", 50, 20)], now, rules);
Check(both.Discount.Amount == 120m, "Best discount chosen when several rules apply");
Check(PrintOrder.Place(customer, [Line("tile.stl", 50, 20)], now, []).Discount == Money.Zero, "No rules, no discount");
var sample = new[] { Line("a.stl", 3000, 50), Line("b.stl", 1, 1), Line("c.stl", 40, 25) };
Check(rules.All(r => sample.All(l => r.Evaluate([l]) is not { } d || (d.Amount.Amount >= 0 && d.Amount.Amount <= l.MaterialCost.Amount))),
    "Every discount rule honours the IDiscountRule contract");
var big = PrintOrder.Place(customer, [Line("vase.stl", 250, 4)], now, rules);
Check(big.Discount.Amount == 120m && big.Total.Amount == 1110m, "Bulk discount 10 percent from 1000 g");

big.StartPrinting();
Rejects(() => big.Cancel(), "Cancel after printing started rejected");
big.Complete();
Check(big.Status == OrderStatus.Completed, "Order lifecycle Placed, Printing, Completed");

var placed = PrintOrder.Place(customer, [Line("clip.stl", 10, 3)], now, rules);
Check(placed.Events.Single() is OrderPlaced { Total: 66m }, "Place raises OrderPlaced with total");
placed.DequeueEvents();
Check(placed.Events.Count == 0, "Dequeue clears raised events");
Rejects(() => placed.Complete(), "Invalid transition rejected");
Check(placed.Events.Count == 0, "Rejected transition raises nothing");
placed.Cancel();
Check(placed.Events.Single() is OrderCancelled c && c.Materials.Single().Grams == 30, "Cancel raises OrderCancelled with material usage");

var abs = new Material(MaterialKind.ABS, "Grey", price, 300);
abs.Reserve(50);
Check(abs.Events.Count == 0, "Reserve above threshold raises nothing");
abs.Reserve(100);
abs.Reserve(10);
Check(abs.Events.OfType<MaterialRunningLow>().Single().AvailableGrams == 150, "MaterialRunningLow raised once when crossing 200 g");

var knownMaterial = Guid.NewGuid();
var validator = new CreateOrderCommandValidator(new FakeAvailability(knownMaterial, 500));
CreateOrderItem Item(string file = "case.stl", int grams = 100, int qty = 1, Guid? material = null) =>
    new(file, material ?? knownMaterial, grams, qty);
async Task<string[]> Errors(CreateOrderCommand command) =>
    (await validator.ValidateAsync(command)).Errors.Select(e => $"{e.PropertyName}: {e.ErrorMessage}").ToArray();

Check((await Errors(new("client@mail.com", [Item()]))).Length == 0, "Valid order command passes validation");
var allErrors = await Errors(new("", [Item("x.png", 0, 51)]));
Check(allErrors.Length >= 4 && allErrors.Any(e => e.StartsWith("Customer")) && allErrors.Any(e => e.StartsWith("Items[0].ModelFile"))
    && allErrors.Any(e => e.StartsWith("Items[0].GramsPerPiece")) && allErrors.Any(e => e.StartsWith("Items[0].Quantity")),
    "All syntactic errors reported at once with field paths");
Check((await Errors(new("not-an-email", [Item()]))).Single().Contains("формат"), "Email format checked");
Check((await Errors(new("", [Item()]))).Single() == "Customer: Вкажіть електронну пошту клієнта.", "Only the first failed rule per field is reported");
Check((await Errors(new("a@b.com", []))).Single().Contains("хоча б одну"), "Empty order rejected by validator");
Check((await Errors(new("a@b.com", Enumerable.Range(0, 11).Select(i => Item($"m{i}.stl", 1)).ToArray()))).Any(e => e.Contains("не більше 10")),
    "Too many positions rejected by validator");
Check((await Errors(new("a@b.com", [Item("a.stl"), Item("A.STL")]))).Single().Contains("повторюється"), "Duplicate model and material rejected by validator");
Check((await Errors(new("a@b.com", [Item(), Item("b.stl", material: Guid.NewGuid())]))).Single().StartsWith("Items[1].MaterialId: Такого матеріалу немає"),
    "Semantic: unknown material reported for its position");
Check((await Errors(new("a@b.com", [Item("a.stl", 300, 1), Item("b.stl", 100, 3)]))).Single().Contains("Недостатньо PLA Test: доступно 500 г, замовлення потребує 600 г"),
    "Semantic: grams summed per material and compared with stock");
Check((await new AddMaterialCommandValidator().ValidateAsync(new AddMaterialCommand("Wood", "", 0.001m, -1))).Errors.Count == 4,
    "Material command: kind, color, price precision, stock checked");
Check(!(await new RestockCommandValidator().ValidateAsync(new RestockCommand(0))).IsValid, "Restock of zero grams rejected");

var dbPath = Path.Combine(Path.GetTempPath(), $"printstudio-checks-{Guid.NewGuid():N}.db");
var settings = new Dictionary<string, string?>
{
    ["Studio:WarehouseEmail"] = "stock@test.local",
    ["ConnectionStrings:PrintStudio"] = $"Data Source={dbPath};Pooling=False"
};
var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
var cache = new RecordingCache();
var services = new ServiceCollection().AddPrintStudio(configuration).AddSingleton<IClock>(new FixedClock(now)).AddSingleton<IReadCache>(cache);
await using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
await provider.EnsurePrintStudioDatabase();
Check(true, "Container validated, SQLite database created");

var classes = new[] { typeof(PrintOrder), typeof(OrdersService), typeof(DependencyInjection) }
    .SelectMany(t => t.Assembly.GetTypes()).Where(t => t is { IsClass: true, IsAbstract: false });
Check(!classes.Any(t => t.GetConstructors().Any(c => c.GetParameters().Any(p => p.ParameterType == typeof(IServiceProvider)))),
    "No class receives IServiceProvider");
var appTypes = typeof(OrdersService).Assembly.GetTypes().Concat(typeof(PrintOrder).Assembly.GetTypes());
Check(!appTypes.Any(t => t.GetConstructors().SelectMany(c => c.GetParameters()).Any(p => p.ParameterType.Namespace?.StartsWith("Microsoft.EntityFrameworkCore") == true)),
    "Application and Domain do not depend on EF Core");

var boundary = new[] { typeof(OrdersService), typeof(IOrderQueries), typeof(IMaterialCatalog), typeof(IPrintQueueReader), typeof(INotificationJournal) };
static IEnumerable<Type> Unwrap(Type t) => t.IsGenericType ? t.GetGenericArguments().SelectMany(Unwrap) : t.IsArray ? Unwrap(t.GetElementType()!) : [t];
var exposed = boundary
    .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
    .SelectMany(m => m.GetParameters().Select(p => p.ParameterType).Append(m.ReturnType))
    .SelectMany(Unwrap);
Check(!exposed.Any(t => t.Assembly == typeof(PrintOrder).Assembly), "API-facing services expose no domain types");

static IEnumerable<Type> ReferencedTypes(Type t)
{
    const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
    var direct = t.GetFields(all).Select(f => f.FieldType)
        .Concat(t.GetProperties(all).Select(p => p.PropertyType))
        .Concat(t.GetConstructors(all).SelectMany(c => c.GetParameters()).Select(p => p.ParameterType))
        .Concat(t.GetMethods(all).SelectMany(m => m.GetParameters().Select(p => p.ParameterType).Append(m.ReturnType)))
        .Concat(t.GetInterfaces())
        .Append(t.BaseType ?? typeof(object));
    return direct.SelectMany(Unwrap);
}
bool InContext(Type t, string context) => t.Namespace is { } ns && ns.StartsWith("PrintStudio.") && ns.EndsWith("." + context);
var studioTypes = typeof(PrintOrder).Assembly.GetTypes().Concat(typeof(OrdersService).Assembly.GetTypes()).ToArray();
Check(!studioTypes.Where(t => InContext(t, "Orders")).SelectMany(ReferencedTypes).Any(r => InContext(r, "Materials"))
    && !studioTypes.Where(t => InContext(t, "Materials")).SelectMany(ReferencedTypes).Any(r => InContext(r, "Orders")),
    "Orders and Materials contexts do not reference each other");
var bridges = typeof(DependencyInjection).Assembly.GetTypes()
    .Where(t => ReferencedTypes(t).Any(r => InContext(r, "Orders")) && ReferencedTypes(t).Any(r => InContext(r, "Materials")))
    .Select(t => t.Namespace).Distinct().ToArray();
Check(bridges.All(ns => ns is "PrintStudio.Infrastructure.Integration" or "PrintStudio.Infrastructure" or "PrintStudio.Infrastructure.Persistence"),
    "Only integration and composition code connects the contexts");

var recordMembers = new HashSet<string> { "ToString", "Equals", "GetHashCode", "Deconstruct", "<Clone>$", "PrintMembers" };
var dtos = typeof(OrdersService).Assembly.GetTypes().Where(t => t.Name.EndsWith("Dto") || t.Name.EndsWith("Command"));
Check(dtos.Count() >= 10 && dtos.All(t => t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
        .All(m => m.IsSpecialName || recordMembers.Contains(m.Name) || m.Name.StartsWith("op_"))),
    "DTOs carry data only, no behaviour");

using (var a = provider.CreateScope())
using (var b = provider.CreateScope())
{
    Check(!ReferenceEquals(a.ServiceProvider.GetRequiredService<OrdersService>(), b.ServiceProvider.GetRequiredService<OrdersService>()),
        "Scoped services are separate per request");
    Check(ReferenceEquals(a.ServiceProvider.GetRequiredService<INotificationJournal>(), b.ServiceProvider.GetRequiredService<INotificationSender>()),
        "Notification journal is one singleton for both roles");
    Check(a.ServiceProvider.GetRequiredService<IMaterialCatalog>() is CachedMaterialCatalog
        && a.ServiceProvider.GetRequiredService<IOrderQueries>() is CachedOrderQueries
        && a.ServiceProvider.GetRequiredService<IMaterialStock>() is MaterialsService,
        "Reads go through cache decorators, stock operations bypass the cache");
}

using (var v = provider.CreateScope())
    Check(v.ServiceProvider.GetService<IValidator<CreateOrderCommand>>() is CreateOrderCommandValidator
        && v.ServiceProvider.GetService<IValidator<AddMaterialCommand>>() is not null
        && v.ServiceProvider.GetService<IValidator<RestockCommand>>() is not null,
        "Validators registered in DI for every command");

Check(Throws(() => new ServiceCollection().AddPrintStudio(new ConfigurationBuilder().Build())), "Missing warehouse email rejected at startup");

async Task<T> Request<T>(Func<IServiceProvider, Task<T>> action)
{
    await using var requestScope = provider.CreateAsyncScope();
    return await action(requestScope.ServiceProvider);
}

var journal = provider.GetRequiredService<INotificationJournal>();
Task<MaterialDetailsDto> Material(Guid id) => Request(sp => sp.GetRequiredService<IMaterialCatalog>().Get(id));
Task<IReadOnlyList<QueueItemDto>> Queue() => Request(sp => sp.GetRequiredService<IPrintQueueReader>().List(default));
Task<OrderDetailsDto> Place(params CreateOrderItem[] items) => Request(sp => sp.GetRequiredService<OrdersService>().Place(new CreateOrderCommand("a@b.com", items)));
Task<OrderStatusDto> Act(Func<OrdersService, Task<OrderStatusDto>> action) => Request(sp => action(sp.GetRequiredService<OrdersService>()));

var petg = await Request(sp => sp.GetRequiredService<IMaterialCatalog>().Add(new AddMaterialCommand("petg", "Orange", 1.5m, 1000)));
var tpu = await Request(sp => sp.GetRequiredService<IMaterialCatalog>().Add(new AddMaterialCommand("TPU", "White", 2m, 100)));
Check((await Material(petg.Id)).StockGrams == 1000, "Material saved and loaded from database");

await RejectsAsync(() => Place(new CreateOrderItem("case.stl", petg.Id, 300, 2), new("tyre.stl", tpu.Id, 60, 2)),
    "Order rejected when one material is short");
Check((await Material(petg.Id)).ReservedGrams == 0, "Unit of Work saved nothing for failed order");
Check((await Request(sp => sp.GetRequiredService<IOrderQueries>().List())).Count == 0, "Failed order not stored");
Check(journal.Recent(10).Count == 0 && (await Queue()).Count == 0, "Rejected order publishes no events");

await RejectsAsync(() => Place(new CreateOrderItem("case.stl", Guid.NewGuid(), 10, 1)), "Unknown material rejected");

var removalsBefore = cache.Removed.Count;
await RejectsAsync(() => Place(new CreateOrderItem("case.stl", petg.Id, 5000, 1)), "Order over stock rejected");
Check(cache.Removed.Count == removalsBefore, "Failed operation does not touch the cache");

var catalogBefore = await Request(sp => sp.GetRequiredService<IMaterialCatalog>().List());
var catalogAgain = await Request(sp => sp.GetRequiredService<IMaterialCatalog>().List());
Check(cache.Hits == 1 && catalogAgain.Single(m => m.Id == petg.Id).AvailableGrams == 1000, "Second catalog read served from cache");

var first = await Place(new CreateOrderItem("case.stl", petg.Id, 300, 2));
Check(cache.Removed.Contains(MaterialCacheKeys.Catalog), "Reservation invalidates material catalog");
Check((await Request(sp => sp.GetRequiredService<IMaterialCatalog>().List())).Single(m => m.Id == petg.Id).AvailableGrams == 400,
    "Catalog read after invalidation shows new availability");

var hitsBefore = cache.Hits;
await Request(sp => sp.GetRequiredService<IOrderQueries>().Get(first.Id));
await Request(sp => sp.GetRequiredService<IOrderQueries>().Get(first.Id));
Check(cache.Hits == hitsBefore + 1 && cache.Contains(OrderCacheKeys.Details(first.Id)), "Order details cached after first read");
Check(cache.StoredTypes.All(t => t.Name.EndsWith("Dto") || t.Name.EndsWith("Dto[]")), "Cache stores DTOs only, never domain entities");
Check(first.Total.ToString(CultureInfo.InvariantCulture) == "930.00" && first.Lines[0].PricePerGram.ToString(CultureInfo.InvariantCulture) == "1.50",
    "Money in DTO always has two decimals");
var summary = (await Request(sp => sp.GetRequiredService<IOrderQueries>().List())).Single();
Check(summary.Id == first.Id && summary.Positions == 1 && summary.Total == first.Total, "Order list returns short summaries");
var catalogItem = (await Request(sp => sp.GetRequiredService<IMaterialCatalog>().List())).First(m => m.Id == petg.Id);
Check(catalogItem.AvailableGrams == 400, "Catalog DTO shows availability for customers");
var loaded = await Request(sp => sp.GetRequiredService<IOrderQueries>().Get(first.Id));
Check(loaded.Lines[0].Material == "PETG Orange" && loaded.Total == first.Total && loaded.Customer == "a@b.com",
    "Order with lines and value objects restored from database");
Check((await Material(petg.Id)).ReservedGrams == 600, "Order and reservation saved together");
Check((await Queue()).Single().OrderId == first.Id, "OrderPlaced puts order into print queue table");
Check(journal.Recent(1)[0].Recipient == "a@b.com", "OrderPlaced notifies customer");

await Act(o => o.Cancel(first.Id));
Check((await Material(petg.Id)).AvailableGrams == 1000, "OrderCancelled releases filament");
Check((await Queue()).Count == 0, "OrderCancelled removes order from queue");

var second = await Place(new CreateOrderItem("case.stl", petg.Id, 450, 2));
Check(journal.Recent(2).Any(n => n.Recipient == "stock@test.local" && n.Text.Contains("100 г")), "Low stock alert sent to warehouse");

await Request(sp => sp.GetRequiredService<IOrderQueries>().Get(second.Id));
await Act(o => o.StartPrinting(second.Id));
Check(!cache.Contains(OrderCacheKeys.Details(second.Id))
    && (await Request(sp => sp.GetRequiredService<IOrderQueries>().Get(second.Id))).Status == "Printing",
    "Status change invalidates cached order details");
Check((await Queue()).Single().Printing, "OrderPrintingStarted marks queue item");
await Act(o => o.Complete(second.Id));
var after = await Material(petg.Id);
Check(after.StockGrams == 100 && after.ReservedGrams == 0, "OrderCompleted consumes filament");
Check((await Queue()).Count == 0, "OrderCompleted removes order from queue");
Check(journal.Recent(1)[0].Text.Contains("надруковано"), "OrderCompleted notifies customer");
Check((await Request(sp => sp.GetRequiredService<IOrderQueries>().Get(second.Id))).Status == "Completed", "Status change persisted");

await using (var a = provider.CreateAsyncScope())
await using (var b = provider.CreateAsyncScope())
{
    var stockA = a.ServiceProvider.GetRequiredService<IMaterialStock>();
    var stockB = b.ServiceProvider.GetRequiredService<IMaterialStock>();
    await stockA.Reserve(tpu.Id, 10);
    await stockB.Reserve(tpu.Id, 20);
    await a.ServiceProvider.GetRequiredService<IUnitOfWork>().Commit(default);
    var conflict = false;
    try { await b.ServiceProvider.GetRequiredService<IUnitOfWork>().Commit(default); }
    catch (ConcurrencyConflictException) { conflict = true; }
    Check(conflict, "Concurrent change of the same material detected");
}
Check((await Material(tpu.Id)).ReservedGrams == 10, "Only the first concurrent change saved");

await using (var fresh = new ServiceCollection().AddPrintStudio(configuration).BuildServiceProvider())
await using (var freshScope = fresh.CreateAsyncScope())
    Check((await freshScope.ServiceProvider.GetRequiredService<IOrderQueries>().List()).Count == 2, "Data survives application restart");

var third = await Place(new CreateOrderItem("cap.stl", petg.Id, 20, 1));
await using (var failing = new ServiceCollection().AddPrintStudio(configuration)
    .AddScoped<IEventSubscription, FailingSubscription>().BuildServiceProvider())
await using (var failingScope = failing.CreateAsyncScope())
{
    var failed = false;
    try { await failingScope.ServiceProvider.GetRequiredService<OrdersService>().StartPrinting(third.Id); }
    catch (InvalidOperationException) { failed = true; }
    Check(failed, "Handler failure is reported to the caller");
}
Check((await Request(sp => sp.GetRequiredService<IOrderQueries>().Get(third.Id))).Status == "Placed"
    && !(await Queue()).Single(q => q.OrderId == third.Id).Printing,
    "Handler failure rolls back the whole operation");

async Task<(bool Hit, long Failures, string Status)> RealCache(int port)
{
    var realSettings = new Dictionary<string, string?>(settings)
    {
        ["Memcached:Servers:0:Address"] = "127.0.0.1",
        ["Memcached:Servers:0:Port"] = port.ToString(),
        ["Memcached:SocketPool:ConnectionTimeout"] = "00:00:01",
        ["Memcached:SocketPool:ReceiveTimeout"] = "00:00:01"
    };
    var realConfig = new ConfigurationBuilder().AddInMemoryCollection(realSettings).Build();
    await using var real = new ServiceCollection().AddPrintStudio(realConfig).BuildServiceProvider();
    var stats = real.GetRequiredService<CacheStatistics>();
    await using (var s1 = real.CreateAsyncScope())
        await s1.ServiceProvider.GetRequiredService<IOrderQueries>().Get(third.Id);
    await using var s2 = real.CreateAsyncScope();
    var status = (await s2.ServiceProvider.GetRequiredService<IOrderQueries>().Get(third.Id)).Status;
    return (stats.Hits > 0, stats.Failures, status);
}

var memcached = await RealCache(11211);
Check(memcached.Hit && memcached.Failures == 0 && memcached.Status == "Placed", "Real Memcached: second read is a cache hit");
var stopwatch = System.Diagnostics.Stopwatch.StartNew();
var down = await RealCache(1);
Check(!down.Hit && down.Status == "Placed" && stopwatch.Elapsed < TimeSpan.FromSeconds(10), "Memcached unavailable: reads fall back to database");

File.Delete(dbPath);

Console.WriteLine($"All {passed} checks passed.");

sealed class FakeAvailability(Guid known, int grams) : IFilamentAvailability
{
    public Task<FilamentStock?> Find(Guid materialId, CancellationToken ct) =>
        Task.FromResult(materialId == known ? new FilamentStock("PLA Test", grams) : null);
}

sealed class RecordingCache : IReadCache
{
    private readonly Dictionary<string, object> _items = [];
    public int Hits { get; private set; }
    public List<string> Removed { get; } = [];
    public IEnumerable<Type> StoredTypes => _items.Values.Select(v => v.GetType());
    public bool Contains(string key) => _items.ContainsKey(key);

    public Task<T?> Get<T>(string key, CancellationToken ct) where T : class
    {
        if (_items.TryGetValue(key, out var value) && value is T typed)
        {
            Hits++;
            return Task.FromResult<T?>(typed);
        }
        return Task.FromResult<T?>(null);
    }

    public Task Set<T>(string key, T value, TimeSpan ttl, CancellationToken ct) where T : class
    {
        _items[key] = value;
        return Task.CompletedTask;
    }

    public Task Remove(string key, CancellationToken ct)
    {
        _items.Remove(key);
        Removed.Add(key);
        return Task.CompletedTask;
    }
}

sealed class FailingSubscription : IEventSubscription
{
    public bool Accepts(IDomainEvent domainEvent) => domainEvent is OrderPrintingStarted;

    public Task Deliver(IDomainEvent domainEvent, CancellationToken ct) =>
        throw new InvalidOperationException("Обробник недоступний.");
}

sealed class FixedClock(DateTimeOffset now) : IClock
{
    public DateTimeOffset Now { get; } = now;
}
