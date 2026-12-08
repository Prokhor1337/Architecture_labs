using PrintStudio.Application.Common;
using PrintStudio.Application.Materials;
using PrintStudio.Application.Orders;
using PrintStudio.Domain.Common;
using PrintStudio.Domain.Materials;
using PrintStudio.Domain.Orders;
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
OrderLine Line(string file, int grams, int qty) => new(new ModelFile(file), pla.Id, grams, qty, price);

Rejects(() => PrintOrder.Place(customer, [], now), "Empty order rejected");
Rejects(() => PrintOrder.Place(customer, [Line("a.stl", 10, 1), Line("A.stl", 10, 2)], now), "Duplicate line rejected");
Rejects(() => Line("a.stl", 0, 1), "Zero weight rejected");

var small = PrintOrder.Place(customer, [Line("cube.stl", 50, 2)], now);
Check(small.Total.Amount == 150m, "Price: 100 g x 1.20 + 30 setup = 150.00");
var big = PrintOrder.Place(customer, [Line("vase.stl", 250, 4)], now);
Check(big.Discount.Amount == 120m && big.Total.Amount == 1110m, "Bulk discount 10 percent from 1000 g");

big.StartPrinting();
Rejects(() => big.Cancel(), "Cancel after printing started rejected");
big.Complete();
Check(big.Status == OrderStatus.Completed, "Order lifecycle Placed, Printing, Completed");

var placed = PrintOrder.Place(customer, [Line("clip.stl", 10, 3)], now);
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

var services = new ServiceCollection().AddPrintStudio().AddSingleton<IClock>(new FixedClock(now));
using var provider = services.BuildServiceProvider();
using var scope = provider.CreateScope();
var sp = scope.ServiceProvider;
var materials = sp.GetRequiredService<MaterialsService>();
var orders = sp.GetRequiredService<OrdersService>();
var queue = sp.GetRequiredService<IPrintQueue>();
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
Check((await queue.List(default)).Single().OrderId == first.Id, "OrderPlaced puts order into print queue");
Check(journal.Recent(1)[0].Recipient == "a@b.com", "OrderPlaced notifies customer");

await orders.Cancel(first.Id);
Check((await materials.Get(petg.Id)).AvailableGrams == 1000, "OrderCancelled releases filament");
Check((await queue.List(default)).Count == 0, "OrderCancelled removes order from queue");

var second = await orders.Place("a@b.com", [new("case.stl", petg.Id, 450, 2)]);
Check(journal.Recent(2).Any(n => n.Recipient == LowStockAlert.Recipient && n.Text.Contains("100 г")), "Low stock alert sent to warehouse");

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
