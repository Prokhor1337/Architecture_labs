# PrintStudio

Студія 3D-друку на замовлення. ASP.NET Core, .NET 10, EF Core, SQLite.

Контексти: Materials (склад філаменту) та Orders (замовлення друку).
Події: OrderPlaced, OrderPrintingStarted, OrderCompleted, OrderCancelled, MaterialRunningLow.
База printstudio.db створюється при першому запуску.

```
dotnet run --project src/PrintStudio.WebApi --launch-profile http
dotnet run --project tests/PrintStudio.Checks
```
