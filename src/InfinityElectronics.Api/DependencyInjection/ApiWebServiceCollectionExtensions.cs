using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace InfinityElectronics.Api.DependencyInjection;

public static class ApiWebServiceCollectionExtensions
{
    public static IServiceCollection AddSecurity(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(o =>
            {
                o.Authority = configuration["Auth:Authority"];
                o.Audience = configuration["Auth:Audience"];
            });

        services.AddAuthorization();

        // CORS Setup
        var allowedOrigins = configuration.GetSection("AllowedOrigins").Get<string[]>() ?? [];
        services.AddCors(o =>
            o.AddDefaultPolicy(p => p.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));

        return services;
    }
}
