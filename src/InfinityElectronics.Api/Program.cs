using FluentValidation;
using InfinityElectronics.Api.DependencyInjection;
using InfinityElectronics.Api.Endpoints;
using InfinityElectronics.Api.Middleware;
using InfinityElectronics.Api.Services;
using InfinityElectronics.Api.Validators;
using InfinityElectronics.Infrastructure.DependencyInjection;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddSecurity(builder.Configuration);

builder.Services.AddValidatorsFromAssemblyContaining<GetProductsRequestValidator>();
builder.Services.AddScoped<IProductQueryService, ProductQueryService>();

builder.Services.AddHealthChecks();

// For endpoint response caching → Redis-backed Output Cache
builder.Services.AddOutputCache();
builder.Services.AddStackExchangeRedisOutputCache(o =>
    o.Configuration = builder.Configuration.GetConnectionString("Redis"));

builder.Services.AddInfrastructureLayer(builder.Configuration);

var app = builder.Build();

await app.Services.EnsureDatabaseCreatedAsync();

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
