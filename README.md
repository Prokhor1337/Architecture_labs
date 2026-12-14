# PrintStudio

Студія 3D-друку на замовлення. ASP.NET Core, .NET 10, EF Core, SQLite, Memcached.

Контексти: Materials (склад філаменту) та Orders (замовлення друку).
Події: OrderPlaced, OrderPrintingStarted, OrderCompleted, OrderCancelled, MaterialRunningLow.
База printstudio.db створюється при першому запуску.
Кеш: Memcached на 127.0.0.1:11211. Без нього застосунок працює, читаючи дані з бази.

```
docker run -d -p 11211:11211 memcached:1.6
dotnet run --project src/PrintStudio.WebApi --launch-profile http
dotnet run --project tests/PrintStudio.Checks
```
