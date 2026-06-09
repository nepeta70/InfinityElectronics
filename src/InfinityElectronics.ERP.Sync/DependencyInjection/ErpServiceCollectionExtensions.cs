using InfinityElectronics.Api.Infrastructure;
using InfinityElectronics.Domain.Ports;
using Microsoft.Extensions.DependencyInjection;

namespace InfinityElectronics.ERP.Sync.DependencyInjection;

public static class ErpServiceCollectionExtensions
{
    public static IServiceCollection AddErpServices(this IServiceCollection services)
    {
        services
            .AddOptions<ErpClientOptions>()
            .BindConfiguration("Erp")
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services
            .AddOptions<SyncWorkerOptions>()
            .BindConfiguration("SyncWorker");

        services.AddHttpClient<IErpClient, ErpHttpClient>(client =>
        {
            client.Timeout = TimeSpan.FromMinutes(2);
        });
        services.AddScoped<ProductSyncService>();
        services.AddHostedService<SyncWorker>();

        services
            .AddHealthChecks()
            .AddCheck<ErpConnectivityCheck>("erp");

        return services;
    }
}