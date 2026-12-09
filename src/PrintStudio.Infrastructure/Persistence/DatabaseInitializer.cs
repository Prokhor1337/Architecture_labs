using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
namespace PrintStudio.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    public static async Task EnsurePrintStudioDatabase(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<PrintStudioDbContext>().Database.EnsureCreatedAsync();
    }
}
