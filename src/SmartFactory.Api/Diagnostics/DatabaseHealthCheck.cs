using Microsoft.Extensions.Diagnostics.HealthChecks;
using SmartFactory.Application.Abstractions;

namespace SmartFactory.Api.Diagnostics;

public sealed class DatabaseHealthCheck(IDatabaseReadinessProbe probe) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var result = await probe.CheckAsync(cancellationToken);
        var data = new Dictionary<string, object> { ["code"] = result.Code };
        return result.Ready
            ? HealthCheckResult.Healthy(result.Description, data)
            : HealthCheckResult.Unhealthy(result.Description, data: data);
    }
}
