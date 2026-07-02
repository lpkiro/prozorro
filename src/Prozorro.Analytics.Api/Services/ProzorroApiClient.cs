using System.Text.Json;

namespace Prozorro.Analytics.Api.Services;

public sealed class ProzorroApiClient(HttpClient httpClient, ProzorroApiThrottle throttle, ILogger<ProzorroApiClient> logger)
{
    public async Task<ProzorroTenderListPage> GetTenderPageAsync(string? offset, int limit, CancellationToken cancellationToken)
    {
        limit = Math.Clamp(limit, 100, 1_000);
        var optFields = Uri.EscapeDataString("status,dateCreated,procuringEntity,contracts,public_modified");
        var path = string.IsNullOrWhiteSpace(offset)
            ? $"tenders?descending=1&limit={limit}&opt_fields={optFields}"
            : $"tenders?descending=1&limit={limit}&opt_fields={optFields}&offset={Uri.EscapeDataString(offset)}";

        using var document = await GetJsonWithRetryAsync(path, cancellationToken);
        var root = document.RootElement;

        var tenders = new List<ProzorroTenderSummary>();
        if (root.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in data.EnumerateArray())
            {
                var id = JsonReader.GetString(item, "id");
                if (!string.IsNullOrWhiteSpace(id))
                {
                    tenders.Add(new ProzorroTenderSummary(
                        id,
                        JsonReader.GetString(item, "status"),
                        JsonReader.GetDateTime(item, "dateCreated")));
                }
            }
        }

        var nextOffset = root.TryGetProperty("next_page", out var nextPage)
            ? JsonReader.GetString(nextPage, "offset")
            : null;

        return new ProzorroTenderListPage(tenders, nextOffset);
    }

    public async Task<JsonDocument> GetTenderAsync(string id, CancellationToken cancellationToken)
    {
        var document = await GetJsonWithRetryAsync($"tenders/{Uri.EscapeDataString(id)}", cancellationToken);
        return document;
    }

    private async Task<JsonDocument> GetJsonWithRetryAsync(string path, CancellationToken cancellationToken)
    {
        const int maxAttempts = 3;

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                using var lease = await throttle.WaitAsync(cancellationToken);
                using var response = await httpClient.GetAsync(path, cancellationToken);

                if ((int)response.StatusCode >= 500 && attempt < maxAttempts)
                {
                    await DelayBeforeRetry(attempt, cancellationToken);
                    continue;
                }

                response.EnsureSuccessStatusCode();
                var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                return await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            }
            catch (HttpRequestException ex) when (attempt < maxAttempts)
            {
                logger.LogWarning(ex, "Prozorro request failed on attempt {Attempt}: {Path}", attempt, path);
                await DelayBeforeRetry(attempt, cancellationToken);
            }
            catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested && attempt < maxAttempts)
            {
                logger.LogWarning(ex, "Prozorro request timed out on attempt {Attempt}: {Path}", attempt, path);
                await DelayBeforeRetry(attempt, cancellationToken);
            }
        }

        throw new InvalidOperationException($"Could not fetch Prozorro API path '{path}'.");
    }

    private static Task DelayBeforeRetry(int attempt, CancellationToken cancellationToken)
    {
        return Task.Delay(TimeSpan.FromMilliseconds(250 * attempt), cancellationToken);
    }
}

public sealed record ProzorroTenderListPage(IReadOnlyList<ProzorroTenderSummary> Tenders, string? NextOffset);

public sealed record ProzorroTenderSummary(string Id, string? Status, DateTime? DateCreated);
