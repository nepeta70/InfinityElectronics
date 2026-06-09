using InfinityElectronics.Api.Endpoints;
using InfinityElectronics.Api.Infrastructure;
using InfinityElectronics.Core.Interfaces;
using InfinityElectronics.ERP.Sync;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// ── OpenAPI (Scalar replaces Swashbuckle in .NET 10) ─────────────────────────
builder.Services.AddOpenApi();

// ── Output caching ───────────────────────────────────────────────────────────
builder.Services.AddOutputCache();

// ── Authentication ───────────────────────────────────────────────────────────
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.Authority = builder.Configuration["Auth:Authority"];
        o.Audience  = builder.Configuration["Auth:Audience"];
    });
builder.Services.AddAuthorization();

// ── Redis distributed cache ──────────────────────────────────────────────────
builder.Services.AddStackExchangeRedisCache(o =>
    o.Configuration = builder.Configuration.GetConnectionString("Redis"));

// ── Repositories (swap for EF Core in production) ───────────────────────────
builder.Services.AddSingleton<IProductRepository,  InMemoryProductRepository>();
builder.Services.AddSingleton<ICategoryRepository, InMemoryCategoryRepository>();

// ── ERP sync ─────────────────────────────────────────────────────────────────
builder.Services
    .AddOptions<ErpClientOptions>()
    .BindConfiguration("Erp")
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services
    .AddOptions<SyncWorkerOptions>()
    .BindConfiguration("SyncWorker");

builder.Services.AddHttpClient<IErpClient, ErpHttpClient>();
builder.Services.AddScoped<ProductSyncService>();
builder.Services.AddHostedService<SyncWorker>();

// ── Health checks ─────────────────────────────────────────────────────────────
builder.Services
    .AddHealthChecks()
    .AddCheck<ErpConnectivityCheck>("erp");

// ── CORS ─────────────────────────────────────────────────────────────────────
var allowedOrigins = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(o =>
    o.AddDefaultPolicy(p => p.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));

// ─────────────────────────────────────────────────────────────────────────────
var app = builder.Build();

app.MapOpenApi();
app.MapScalarApiReference();     // /scalar/v1

app.UseHttpsRedirection();
app.UseCors();
app.UseOutputCache();
app.UseAuthentication();
app.UseAuthorization();

app.MapProductEndpoints();
app.MapHealthChecks("/health");

app.Run();

// Expose for WebApplicationFactory in integration tests
public partial class Program;
