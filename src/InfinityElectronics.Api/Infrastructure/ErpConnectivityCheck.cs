using InfinityElectronics.Core.Interfaces;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace InfinityElectronics.Api.Infrastructure;

public sealed class ErpConnectivityCheck(IErpClient erp) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
    {
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(5));
            var cats = await erp.FetchCategoriesAsync(cts.Token);
            return HealthCheckResult.Healthy($"ERP reachable — {cats.Count} categories.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Degraded($"ERP unreachable: {ex.Message}");
        }
    }
}
