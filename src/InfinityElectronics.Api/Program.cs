using InfinityElectronics.Api.DependencyInjection;
using InfinityElectronics.Api.Endpoints;
using InfinityElectronics.Api.Middleware;
using InfinityElectronics.Api.Validators;
using InfinityElectronics.ERP.Sync.DependencyInjection;
using InfinityElectronics.Infrastructure.DependencyInjection;
using Scalar.AspNetCore;
using FluentValidation;

var builder = WebApplication.CreateBuilder(args);

// ── OpenAPI (Scalar replaces Swashbuckle in .NET 10) ─────────────────────────
builder.Services.AddOpenApi();

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddSecurity(builder.Configuration);

builder.Services.AddValidatorsFromAssemblyContaining<GetProductsRequestValidator>();

// ── Output caching ───────────────────────────────────────────────────────────
builder.Services.AddOutputCache();

// ── Redis distributed cache ──────────────────────────────────────────────────
builder.Services.AddStackExchangeRedisCache(o =>
    o.Configuration = builder.Configuration.GetConnectionString("Redis"));

// ── Repositories (swap for EF Core in production) ───────────────────────────
builder.Services.AddInfrastructureLayer();

// ── ERP sync ─────────────────────────────────────────────────────────────────
builder.Services.AddErpServices();

// ─────────────────────────────────────────────────────────────────────────────
var app = builder.Build();

app.MapOpenApi();
app.MapScalarApiReference(options =>
{
    options.WithTitle("InfinityElectronics Catalog API");
});     // /scalar/v1

app.UseHttpsRedirection();
app.UseCors();
app.UseOutputCache();
app.UseAuthentication();
app.UseAuthorization();

app.UseMiddleware<ApiKeyAuthenticationMiddleware>();

app.MapProductEndpoints();
app.MapHealthChecks("/health");

app.Run();

// Expose for WebApplicationFactory in integration tests
public partial class Program;
