using PrintStudio.Application.Common;
using PrintStudio.Application.Materials;
using PrintStudio.Application.Orders;
using PrintStudio.Domain.Common;
using PrintStudio.Domain.Materials;
using PrintStudio.Domain.Orders;
using PrintStudio.Infrastructure.Integration;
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

var materials = new MaterialsService(new InMemoryMaterialRepository());
var orders = new OrdersService(new InMemoryPrintOrderRepository(), new FilamentSupplyAdapter(materials), new FixedClock(now));

var petg = await materials.Add("petg", "Orange", 1.5m, 1000);
var tpu = await materials.Add("TPU", "White", 2m, 100);
await RejectsAsync(() => materials.Add("Wood", "Brown", 1m, 10), "Unknown material kind rejected");

await RejectsAsync(() => orders.Place("a@b.com",
    [new("case.stl", petg.Id, 300, 2), new("tyre.stl", tpu.Id, 60, 2)]),
    "Order rejected when one material is short");
Check((await materials.Get(petg.Id)).ReservedGrams == 0, "Partial reservation rolled back");

await RejectsAsync(() => orders.Place("a@b.com", [new("case.stl", Guid.NewGuid(), 10, 1)]), "Unknown material rejected");

var order = await orders.Place("a@b.com", [new("case.stl", petg.Id, 300, 2)]);
Check((await materials.Get(petg.Id)).AvailableGrams == 400, "Placing reserves filament");
await orders.Cancel(order.Id);
Check((await materials.Get(petg.Id)).AvailableGrams == 1000, "Cancelling releases filament");

var printed = await orders.Place("a@b.com", [new("case.stl", petg.Id, 300, 1)]);
await orders.StartPrinting(printed.Id);
await orders.Complete(printed.Id);
var after = await materials.Get(petg.Id);
Check(after.StockGrams == 700 && after.ReservedGrams == 0, "Completing consumes filament");

Console.WriteLine($"All {passed} checks passed.");

sealed class FixedClock(DateTimeOffset now) : IClock
{
    public DateTimeOffset Now { get; } = now;
}
