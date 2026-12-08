using Microsoft.Extensions.DependencyInjection;
using PrintStudio.Application.Common;
using PrintStudio.Application.Common.Events;
using PrintStudio.Application.Materials;
using PrintStudio.Application.Notifications;
using PrintStudio.Application.Orders;
using PrintStudio.Application.Production;
using PrintStudio.Domain.Materials;
using PrintStudio.Domain.Orders;
using PrintStudio.Infrastructure.Events;
using PrintStudio.Infrastructure.Integration;
using PrintStudio.Infrastructure.Notifications;
using PrintStudio.Infrastructure.Persistence;
using PrintStudio.Infrastructure.Production;
namespace PrintStudio.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddPrintStudio(this IServiceCollection services)
    {
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IMaterialRepository, InMemoryMaterialRepository>();
        services.AddSingleton<IPrintOrderRepository, InMemoryPrintOrderRepository>();
        services.AddSingleton<InMemoryPrintQueue>();
        services.AddSingleton<IPrintQueueWriter>(sp => sp.GetRequiredService<InMemoryPrintQueue>());
        services.AddSingleton<IPrintQueueReader>(sp => sp.GetRequiredService<InMemoryPrintQueue>());
        services.AddSingleton<JournalNotificationSender>();
        services.AddSingleton<INotificationSender>(sp => sp.GetRequiredService<JournalNotificationSender>());
        services.AddSingleton<INotificationJournal>(sp => sp.GetRequiredService<JournalNotificationSender>());

        services.AddScoped<IDomainEventPublisher, InProcessEventPublisher>();
        services.AddScoped<MaterialsService>();
        services.AddScoped<IMaterialCatalog>(sp => sp.GetRequiredService<MaterialsService>());
        services.AddScoped<IMaterialStock>(sp => sp.GetRequiredService<MaterialsService>());

        services.AddScoped<FilamentSupplyAdapter>();
        services.AddScoped<IFilamentPricing>(sp => sp.GetRequiredService<FilamentSupplyAdapter>());
        services.AddScoped<IFilamentReservation>(sp => sp.GetRequiredService<FilamentSupplyAdapter>());

        services.AddSingleton<IDiscountRule, BulkWeightDiscount>();
        services.AddSingleton<IDiscountRule, BatchSizeDiscount>();
        services.AddScoped<OrderLineFactory>();
        services.AddScoped<FilamentReserver>();
        services.AddScoped<OrdersService>();
        services.AddScoped<OrderQueries>();

        services.AddScoped<IDomainEventHandler<OrderCompleted>, FilamentOnOrderFinished>();
        services.AddScoped<IDomainEventHandler<OrderCancelled>, FilamentOnOrderFinished>();
        services.AddScoped<IDomainEventHandler<OrderPlaced>, PrintQueueProjection>();
        services.AddScoped<IDomainEventHandler<OrderPrintingStarted>, PrintQueueProjection>();
        services.AddScoped<IDomainEventHandler<OrderCompleted>, PrintQueueProjection>();
        services.AddScoped<IDomainEventHandler<OrderCancelled>, PrintQueueProjection>();
        services.AddScoped<IDomainEventHandler<OrderPlaced>, CustomerNotifications>();
        services.AddScoped<IDomainEventHandler<OrderCompleted>, CustomerNotifications>();
        services.AddScoped<IDomainEventHandler<OrderCancelled>, CustomerNotifications>();
        services.AddScoped<IDomainEventHandler<MaterialRunningLow>, LowStockAlert>();

        return services;
    }
}
