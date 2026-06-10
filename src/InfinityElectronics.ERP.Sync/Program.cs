
using InfinityElectronics.ERP.Sync;
using InfinityElectronics.ERP.Sync.DependencyInjection;
using InfinityElectronics.Infrastructure.DependencyInjection;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddHostedService<SyncWorker>();
builder.Services.AddInfrastructureLayer(builder.Configuration);
builder.Services.AddErpServices();

var host = builder.Build();

//await host.Services.EnsureDatabaseCreatedAsync();
await host.RunAsync();
