using InfinityElectronics.Domain.Ports;
using InfinityElectronics.Infrastructure.Data;
using InfinityElectronics.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace InfinityElectronics.Infrastructure.DependencyInjection;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructureLayer(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(
        configuration.GetConnectionString("Postgres"),
        npgsql => npgsql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName)));

        services.AddScoped<CategoryRepository>();
        services.AddScoped<ICategoryReadRepository>(sp => sp.GetRequiredService<CategoryRepository>());
        services.AddScoped<ICategoryWriteRepository>(sp => sp.GetRequiredService<CategoryRepository>());

        services.AddScoped<ProductRepository>();
        services.AddScoped<IProductReadRepository>(sp => sp.GetRequiredService<ProductRepository>());
        services.AddScoped<IProductWriteRepository>(sp => sp.GetRequiredService<ProductRepository>());
        // Repositories (Swap for EF Core / PostgreSQL in production)
        //services.AddSingleton<IProductReadRepository, InMemoryProductRepository>();
        //services.AddSingleton<IProductWriteRepository, InMemoryProductRepository>();
        //services.AddSingleton<ICategoryReadRepository, InMemoryCategoryRepository>();
        //services.AddSingleton<ICategoryWriteRepository, InMemoryCategoryRepository>();

        return services;
    }

    public static async Task EnsureDatabaseCreatedAsync(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.EnsureCreatedAsync();
    }

    //public static async Task EnsureCatalogSeededAsync(this IServiceProvider services)
    //{
    //    await using var scope = services.CreateAsyncScope();
    //    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    //    if (await dbContext.Products.AnyAsync())
    //    {
    //        return;
    //    }

    //    var syncService = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    //    await syncService.SyncAsync();
    //}
}