namespace Prozorro.Analytics.Api.Domain;

public sealed class ImportRun
{
    public long Id { get; set; }
    public DateTimeOffset StartedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? FinishedAt { get; set; }
    public int ScannedCount { get; set; }
    public int MatchedCount { get; set; }
    public int ImportedCount { get; set; }
    public string? Error { get; set; }
}
