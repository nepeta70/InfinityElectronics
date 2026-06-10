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
                npgsql =>
                {
                    npgsql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName);

                    // Enable automatic retries for transient database errors
                    npgsql.EnableRetryOnFailure(
                        maxRetryCount: 5,
                        maxRetryDelay: TimeSpan.FromSeconds(30),
                        errorCodesToAdd: null // Automatically includes standard PostgreSQL transient error codes
                    );
                }));

        services.AddScoped<CategoryRepository>();
        services.AddScoped<ICategoryReadRepository>(sp => sp.GetRequiredService<CategoryRepository>());
        services.AddScoped<ICategoryWriteRepository>(sp => sp.GetRequiredService<CategoryRepository>());

        services.AddScoped<ProductRepository>();
        services.AddScoped<IProductReadRepository>(sp => sp.GetRequiredService<ProductRepository>());
        services.AddScoped<IProductWriteRepository>(sp => sp.GetRequiredService<ProductRepository>());

        return services;
    }

    public static async Task EnsureDatabaseCreatedAsync(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.EnsureCreatedAsync();
    }
}