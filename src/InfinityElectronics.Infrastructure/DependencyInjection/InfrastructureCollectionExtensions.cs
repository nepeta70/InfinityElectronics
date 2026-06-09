using InfinityElectronics.Domain.Ports;
using InfinityElectronics.Infrastructure.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace InfinityElectronics.Infrastructure.DependencyInjection;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructureLayer(this IServiceCollection services)
    {
        // Repositories (Swap for EF Core / PostgreSQL in production)
        services.AddSingleton<IProductReadRepository, InMemoryProductRepository>();
        services.AddSingleton<IProductWriteRepository, InMemoryProductRepository>();
        services.AddSingleton<ICategoryReadRepository, InMemoryCategoryRepository>();
        services.AddSingleton<ICategoryWriteRepository, InMemoryCategoryRepository>();

        return services;
    }
}