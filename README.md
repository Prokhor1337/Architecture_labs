# PrintStudio

Студія 3D-друку на замовлення. ASP.NET Core, .NET 10.

Контексти: Materials (склад філаменту) та Orders (замовлення друку).
Події: OrderPlaced, OrderPrintingStarted, OrderCompleted, OrderCancelled, MaterialRunningLow.

```
dotnet run --project src/PrintStudio.WebApi --launch-profile http
dotnet run --project tests/PrintStudio.Checks
```
