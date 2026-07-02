using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Prozorro.Analytics.Api.Services;

public sealed class ProzorroApiHealthCheck(IHttpClientFactory httpClientFactory) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            var client = httpClientFactory.CreateClient("prozorro-health");
            using var response = await client.GetAsync("tenders?descending=1", cancellationToken);
            return response.IsSuccessStatusCode
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Degraded($"Prozorro API returned {(int)response.StatusCode}.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Degraded("Prozorro API health check failed.", ex);
        }
    }
}
