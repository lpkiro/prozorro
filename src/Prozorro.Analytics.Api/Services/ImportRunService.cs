using Microsoft.EntityFrameworkCore;
using Prozorro.Analytics.Api.Contracts;
using Prozorro.Analytics.Api.Data;
using Prozorro.Analytics.Api.Domain;

namespace Prozorro.Analytics.Api.Services;

public sealed class ImportRunService(ProzorroDbContext db)
{
    public async Task<ImportRunDto> CreateQueuedRunAsync(CancellationToken cancellationToken)
    {
        var run = new ImportRun
        {
            StartedAt = DateTimeOffset.UtcNow
        };

        db.ImportRuns.Add(run);
        await db.SaveChangesAsync(cancellationToken);

        return ToDto(run);
    }

    public async Task<ImportRunDto?> GetAsync(long id, CancellationToken cancellationToken)
    {
        var run = await db.ImportRuns.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        return run is null ? null : ToDto(run);
    }

    public async Task<ImportRunDto?> GetLatestAsync(CancellationToken cancellationToken)
    {
        var run = await db.ImportRuns
            .AsNoTracking()
            .OrderByDescending(x => x.Id)
            .FirstOrDefaultAsync(cancellationToken);

        return run is null ? null : ToDto(run);
    }

    public static ImportRunDto ToDto(ImportRun importRun)
    {
        return new ImportRunDto(
            importRun.Id,
            importRun.StartedAt,
            importRun.FinishedAt,
            importRun.ScannedCount,
            importRun.MatchedCount,
            importRun.ImportedCount,
            importRun.Error);
    }
}
