namespace InfinityElectronics.Api.Middleware;

/// <summary>
/// Lightweight API key gate for frontend and partner integrations.
/// In production, keys would be stored in Azure Key Vault and rotated via CI/CD.
/// </summary>
public sealed class ApiKeyAuthenticationMiddleware(
    RequestDelegate next,
    IConfiguration configuration,
    ILogger<ApiKeyAuthenticationMiddleware> logger)
{
    private const string ApiKeyHeaderName = "X-Api-Key";

    public async Task InvokeAsync(HttpContext context)
    {
        if (IsDocumentationPath(context.Request.Path))
        {
            await next(context);
            return;
        }

        var configuredKey = configuration["ApiSecurity:ApiKey"];
        if (string.IsNullOrWhiteSpace(configuredKey))
        {
            await next(context);
            return;
        }

        if (!context.Request.Headers.TryGetValue(ApiKeyHeaderName, out var providedKey)
            || !string.Equals(providedKey, configuredKey, StringComparison.Ordinal))
        {
            logger.LogWarning("Rejected request without valid API key from {RemoteIp}", context.Connection.RemoteIpAddress);
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new { message = "Invalid or missing API key." });
            return;
        }

        await next(context);
    }

    private static bool IsDocumentationPath(PathString path)
    {
        var value = path.Value ?? string.Empty;
        return value.StartsWith("/openapi", StringComparison.OrdinalIgnoreCase)
            || value.StartsWith("/scalar", StringComparison.OrdinalIgnoreCase);
    }
}
