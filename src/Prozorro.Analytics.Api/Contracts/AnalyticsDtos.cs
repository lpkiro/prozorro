namespace Prozorro.Analytics.Api.Contracts;

public sealed record SavingsDto(decimal TotalSavings);

public sealed record TopEntityDto(string Name, decimal ContractAmount);

public sealed record ImportRunDto(
    long Id,
    DateTimeOffset StartedAt,
    DateTimeOffset? FinishedAt,
    int ScannedCount,
    int MatchedCount,
    int ImportedCount,
    string? Error);
