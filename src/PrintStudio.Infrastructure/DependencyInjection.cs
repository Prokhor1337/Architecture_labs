using Enyim.Caching;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PrintStudio.Application.Common;
using PrintStudio.Application.Common.Caching;
using PrintStudio.Application.Common.Events;
using PrintStudio.Application.Materials;
using PrintStudio.Application.Notifications;
using PrintStudio.Application.Orders;
using PrintStudio.Application.Production;
using PrintStudio.Domain.Common;
using PrintStudio.Domain.Materials;
using PrintStudio.Domain.Orders;
using PrintStudio.Infrastructure.Caching;
using PrintStudio.Infrastructure.Events;
using PrintStudio.Infrastructure.Integration;
using PrintStudio.Infrastructure.Notifications;
using PrintStudio.Infrastructure.Persistence;
using PrintStudio.Infrastructure.Production;
namespace PrintStudio.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddPrintStudio(this IServiceCollection services, IConfiguration configuration) =>
        services
            .AddStudioSettings(configuration)
            .AddPersistence(configuration)
            .AddCaching(configuration)
            .AddMaterialsContext()
            .AddOrdersContext()
            .AddValidation()
            .AddNotifications()
            .AddEvents();

    private static IServiceCollection AddStudioSettings(this IServiceCollection services, IConfiguration configuration)
    {
        var contacts = configuration.GetSection("Studio").Get<StudioContacts>() ?? new StudioContacts();
        _ = new Email(contacts.WarehouseEmail);
        services.AddSingleton(contacts);
        services.AddSingleton<IClock, SystemClock>();
        return services;
    }

    private static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("PrintStudio")
            ?? throw new InvalidOperationException("Не задано рядок підключення ConnectionStrings:PrintStudio.");
        services.AddDbContext<PrintStudioDbContext>(options => options.UseSqlite(connectionString));
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddScoped<IMaterialRepository, EfMaterialRepository>();
        services.AddScoped<IPrintOrderRepository, EfPrintOrderRepository>();
        services.AddScoped<EfPrintQueue>();
        services.AddScoped<IPrintQueueWriter>(sp => sp.GetRequiredService<EfPrintQueue>());
        services.AddScoped<IPrintQueueReader>(sp => sp.GetRequiredService<EfPrintQueue>());
        return services;
    }

    private static IServiceCollection AddCaching(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddLogging();
        services.AddEnyimMemcached(configuration.GetSection("Memcached"));
        services.AddSingleton(configuration.GetSection("Caching").Get<CachingOptions>() ?? new CachingOptions());
        services.AddSingleton<CacheStatistics>();
        services.AddSingleton<IReadCache, MemcachedReadCache>();
        return services;
    }

    private static IServiceCollection AddMaterialsContext(this IServiceCollection services)
    {
        services.AddSingleton<IMaterialMapper, MaterialMapper>();
        services.AddScoped<MaterialsService>();
        services.AddScoped<IMaterialCatalog, CachedMaterialCatalog>();
        services.AddScoped<IMaterialStock>(sp => sp.GetRequiredService<MaterialsService>());
        return services;
    }

    private static IServiceCollection AddOrdersContext(this IServiceCollection services)
    {
        services.AddScoped<FilamentSupplyAdapter>();
        services.AddScoped<IFilamentPricing>(sp => sp.GetRequiredService<FilamentSupplyAdapter>());
        services.AddScoped<IFilamentReservation>(sp => sp.GetRequiredService<FilamentSupplyAdapter>());
        services.AddScoped<IFilamentAvailability>(sp => sp.GetRequiredService<FilamentSupplyAdapter>());
        services.AddSingleton<IDiscountRule, BulkWeightDiscount>();
        services.AddSingleton<IDiscountRule, BatchSizeDiscount>();
        services.AddSingleton<IOrderMapper, OrderMapper>();
        services.AddScoped<OrderLineFactory>();
        services.AddScoped<FilamentReserver>();
        services.AddScoped<OrdersService>();
        services.AddScoped<OrderQueries>();
        services.AddScoped<IOrderQueries, CachedOrderQueries>();
        return services;
    }

    private static IServiceCollection AddValidation(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<CreateOrderCommandValidator>(ServiceLifetime.Scoped, includeInternalTypes: false);
        return services;
    }

    private static IServiceCollection AddNotifications(this IServiceCollection services)
    {
        services.AddSingleton<JournalNotificationSender>();
        services.AddSingleton<INotificationSender>(sp => sp.GetRequiredService<JournalNotificationSender>());
        services.AddSingleton<INotificationJournal>(sp => sp.GetRequiredService<JournalNotificationSender>());
        return services;
    }

    private static IServiceCollection AddEvents(this IServiceCollection services)
    {
        services.AddScoped<Func<IEnumerable<IEventSubscription>>>(sp => sp.GetServices<IEventSubscription>);
        services.AddScoped<IDomainEventPublisher, InProcessEventPublisher>();
        return services
            .AddEventHandler<OrderCompleted, FilamentOnOrderFinished>()
            .AddEventHandler<OrderCancelled, FilamentOnOrderFinished>()
            .AddEventHandler<OrderPlaced, PrintQueueProjection>()
            .AddEventHandler<OrderPrintingStarted, PrintQueueProjection>()
            .AddEventHandler<OrderCompleted, PrintQueueProjection>()
            .AddEventHandler<OrderCancelled, PrintQueueProjection>()
            .AddEventHandler<OrderPlaced, CustomerNotifications>()
            .AddEventHandler<OrderCompleted, CustomerNotifications>()
            .AddEventHandler<OrderCancelled, CustomerNotifications>()
            .AddEventHandler<MaterialRunningLow, LowStockAlert>();
    }

    private static IServiceCollection AddEventHandler<TEvent, THandler>(this IServiceCollection services)
        where TEvent : IDomainEvent
        where THandler : class, IDomainEventHandler<TEvent>
    {
        services.TryAddScoped<THandler>();
        services.AddScoped<IEventSubscription, EventSubscription<TEvent, THandler>>();
        return services;
    }
}
