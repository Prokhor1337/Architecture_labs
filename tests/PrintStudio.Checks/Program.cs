using PrintStudio.Application.Common;
using PrintStudio.Application.Materials;
using PrintStudio.Application.Orders;
using PrintStudio.Domain.Common;
using PrintStudio.Domain.Materials;
using PrintStudio.Domain.Orders;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PrintStudio.Application.Notifications;
using PrintStudio.Application.Production;
using PrintStudio.Infrastructure;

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

var configuration = new ConfigurationBuilder()
    .AddInMemoryCollection(new Dictionary<string, string?> { ["Studio:WarehouseEmail"] = "stock@test.local" })
    .Build();
var services = new ServiceCollection().AddPrintStudio(configuration).AddSingleton<IClock>(new FixedClock(now));
using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
Check(true, "Container validated: lifetimes and registrations");

var classes = new[] { typeof(PrintOrder), typeof(OrdersService), typeof(DependencyInjection) }
    .SelectMany(t => t.Assembly.GetTypes()).Where(t => t is { IsClass: true, IsAbstract: false });
Check(!classes.Any(t => t.GetConstructors().Any(c => c.GetParameters().Any(p => p.ParameterType == typeof(IServiceProvider)))),
    "No class receives IServiceProvider");

using (var a = provider.CreateScope())
using (var b = provider.CreateScope())
{
    Check(!ReferenceEquals(a.ServiceProvider.GetRequiredService<OrdersService>(), b.ServiceProvider.GetRequiredService<OrdersService>()),
        "Scoped services are separate per request");
    Check(ReferenceEquals(a.ServiceProvider.GetRequiredService<INotificationJournal>(), b.ServiceProvider.GetRequiredService<INotificationSender>()),
        "Notification journal is one singleton for both roles");
}

Check(Throws(() => new ServiceCollection().AddPrintStudio(new ConfigurationBuilder().Build())), "Missing warehouse email rejected at startup");

using var scope = provider.CreateScope();
var sp = scope.ServiceProvider;
var materials = sp.GetRequiredService<IMaterialCatalog>();
var orders = sp.GetRequiredService<OrdersService>();
var queue = sp.GetRequiredService<IPrintQueueReader>();
var queries = sp.GetRequiredService<OrderQueries>();
Check(ReferenceEquals(materials, sp.GetRequiredService<IMaterialStock>()), "Catalog and stock roles share one scoped service");
var journal = sp.GetRequiredService<INotificationJournal>();

var petg = await materials.Add("petg", "Orange", 1.5m, 1000);
var tpu = await materials.Add("TPU", "White", 2m, 100);

await RejectsAsync(() => orders.Place("a@b.com",
    [new("case.stl", petg.Id, 300, 2), new("tyre.stl", tpu.Id, 60, 2)]),
    "Order rejected when one material is short");
Check((await materials.Get(petg.Id)).ReservedGrams == 0, "Partial reservation rolled back");
Check(journal.Recent(10).Count == 0 && (await queue.List(default)).Count == 0, "Rejected order publishes no events");

await RejectsAsync(() => orders.Place("a@b.com", [new("case.stl", Guid.NewGuid(), 10, 1)]), "Unknown material rejected");

var first = await orders.Place("a@b.com", [new("case.stl", petg.Id, 300, 2)]);
Check((await queries.Get(first.Id)).Lines[0].Material == "PETG Orange", "Order keeps material title snapshot");
Check((await queue.List(default)).Single().OrderId == first.Id, "OrderPlaced puts order into print queue");
Check(journal.Recent(1)[0].Recipient == "a@b.com", "OrderPlaced notifies customer");

await orders.Cancel(first.Id);
Check((await materials.Get(petg.Id)).AvailableGrams == 1000, "OrderCancelled releases filament");
Check((await queue.List(default)).Count == 0, "OrderCancelled removes order from queue");

var second = await orders.Place("a@b.com", [new("case.stl", petg.Id, 450, 2)]);
Check(journal.Recent(2).Any(n => n.Recipient == "stock@test.local" && n.Text.Contains("100 г")), "Low stock alert sent to warehouse");

await orders.StartPrinting(second.Id);
Check((await queue.List(default)).Single().Printing, "OrderPrintingStarted marks queue item");
await orders.Complete(second.Id);
var after = await materials.Get(petg.Id);
Check(after.StockGrams == 100 && after.ReservedGrams == 0, "OrderCompleted consumes filament");
Check((await queue.List(default)).Count == 0, "OrderCompleted removes order from queue");
Check(journal.Recent(1)[0].Text.Contains("надруковано"), "OrderCompleted notifies customer");

Console.WriteLine($"All {passed} checks passed.");

sealed class FixedClock(DateTimeOffset now) : IClock
{
    public DateTimeOffset Now { get; } = now;
}
