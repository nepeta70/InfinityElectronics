using InfinityElectronics.ERP.Sync.Health;
using InfinityElectronics.ERP.Sync.Ports;
using InfinityElectronics.ERP.Sync.Services;
using InfinityElectronics.ERP.Sync.Worker;
using Polly;
using StackExchange.Redis;

namespace InfinityElectronics.ERP.Sync.DependencyInjection;

public static class ErpServiceCollectionExtensions
{
    public static IServiceCollection AddErpServices(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddOptions<ErpClientOptions>()
            .BindConfiguration("Erp")
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services
            .AddOptions<SyncWorkerOptions>()
            .BindConfiguration("SyncWorker");

        // Bind options explicitly to access values if needed, or rely on standard handler defaults
        services.AddHttpClient<IErpClient, ErpHttpClient>(client =>
        {
            // Total underlying lifecycle timeout if everything hangs completely
            client.Timeout = TimeSpan.FromMinutes(2);
        })
        .AddStandardResilienceHandler(options =>
        {
            // 1. RETRY WITH JITTER CONFIGURATION
            // Automatically fires on: 5xx errors, 408 (Timeout), or HttpRequestExceptions
            options.Retry.MaxRetryAttempts = 3;
            options.Retry.BackoffType = DelayBackoffType.Exponential;
            options.Retry.UseJitter = true; // Prevents "thundering herd" effect on ERP system
            options.Retry.Delay = TimeSpan.FromSeconds(2); // Base interval: 2s, 4s, 8s (+ random jitter)

            // 2. CIRCUIT BREAKER CONFIGURATION
            // Trips the circuit if requests continuously fail, preventing resource starvation
            options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(30);
            options.CircuitBreaker.FailureRatio = 0.5; // Trip if 50% of requests fail within the sampling window
            options.CircuitBreaker.MinimumThroughput = 8; // At least 8 requests must pass through before calculating ratio
            options.CircuitBreaker.BreakDuration = TimeSpan.FromSeconds(15); // Duration the circuit stays open before trying again

            // 3. ATTEMPT TIMEOUT
            // Max time allowed for any individual HTTP execution attempt before triggering a retry
            options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(15);
        });

        services.AddScoped<ProductSyncService>();
        services.AddHostedService<SyncWorker>();

        services
            .AddHealthChecks()
            .AddCheck<ErpConnectivityCheck>("erp");

        var redisConnectionString = configuration.GetConnectionString("Redis");
        ArgumentNullException.ThrowIfNull(redisConnectionString);

        services.AddStackExchangeRedisCache(o =>
            o.Configuration = redisConnectionString);
        services.AddStackExchangeRedisOutputCache(o =>
            o.Configuration = redisConnectionString);

        services.AddSingleton<IConnectionMultiplexer>(sp =>
            ConnectionMultiplexer.Connect(redisConnectionString));
        return services;
    }
}