using Microsoft.EntityFrameworkCore;
using Prozorro.Analytics.Api.Contracts;
using Prozorro.Analytics.Api.Data;
using Prozorro.Analytics.Api.Domain;

namespace Prozorro.Analytics.Api.Services;

public sealed class ProzorroImportService(
    ProzorroApiClient apiClient,
    ProzorroDbContext db,
    IConfiguration configuration,
    ILogger<ProzorroImportService> logger)
{
    private static readonly DateTime DateFrom = new(2025, 12, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime DateTo = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public async Task<ImportRunDto> RunAsync(int maxPages, int maxDetails, string? offset, CancellationToken cancellationToken)
    {
        var importRun = new ImportRun();
        db.ImportRuns.Add(importRun);
        await db.SaveChangesAsync(cancellationToken);

        await ExecuteRunAsync(importRun, maxPages, maxDetails, offset, cancellationToken);
        return ImportRunService.ToDto(importRun);
    }

    public async Task RunExistingAsync(long importRunId, int maxPages, int maxDetails, string? offset, CancellationToken cancellationToken)
    {
        var importRun = await db.ImportRuns.FindAsync([importRunId], cancellationToken)
            ?? throw new InvalidOperationException($"Import run {importRunId} was not found.");

        await ExecuteRunAsync(importRun, maxPages, maxDetails, offset, cancellationToken);
    }

    private async Task ExecuteRunAsync(ImportRun importRun, int maxPages, int maxDetails, string? offset, CancellationToken cancellationToken)
    {
        maxPages = Math.Clamp(maxPages, 1, 100);
        maxDetails = Math.Clamp(maxDetails, 1, 5_000);
        var pageLimit = Math.Clamp(configuration.GetValue("ImportDefaults:PageLimit", 500), 100, 1_000);
        var detailsFetched = 0;

        try
        {
            var nextOffset = string.IsNullOrWhiteSpace(offset)
                ? configuration["ImportDefaults:Offset"]
                : offset;
            importRun.StartedAt = DateTimeOffset.UtcNow;
            importRun.FinishedAt = null;
            importRun.Error = null;
            await db.SaveChangesAsync(cancellationToken);

            for (var page = 0; page < maxPages && detailsFetched < maxDetails; page++)
            {
                var tenderPage = await apiClient.GetTenderPageAsync(nextOffset, pageLimit, cancellationToken);
                nextOffset = tenderPage.NextOffset;

                if (tenderPage.Tenders.Count == 0)
                {
                    break;
                }

                foreach (var tender in tenderPage.Tenders)
                {
                    if (detailsFetched >= maxDetails)
                    {
                        break;
                    }

                    importRun.ScannedCount++;

                    if (!IsPotentialMatch(tender))
                    {
                        continue;
                    }

                    detailsFetched++;
                    using var detail = await apiClient.GetTenderAsync(tender.Id, cancellationToken);
                    var snapshot = ProzorroTenderMapper.TryMap(detail);
                    if (snapshot is null)
                    {
                        continue;
                    }

                    importRun.MatchedCount++;
                    await UpsertTenderAsync(snapshot, cancellationToken);
                    importRun.ImportedCount++;
                }

                if (string.IsNullOrWhiteSpace(nextOffset))
                {
                    break;
                }
            }

            importRun.FinishedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Prozorro import failed");
            importRun.FinishedAt = DateTimeOffset.UtcNow;
            importRun.Error = ex.Message;
            await db.SaveChangesAsync(CancellationToken.None);
        }
    }

    private static bool IsPotentialMatch(ProzorroTenderSummary tender)
    {
        return tender.Status?.Equals("complete", StringComparison.OrdinalIgnoreCase) == true
            && tender.DateCreated >= DateFrom
            && tender.DateCreated < DateTo;
    }

    private async Task UpsertTenderAsync(TenderSnapshot snapshot, CancellationToken cancellationToken)
    {
        var tender = await db.Tenders
            .Include(x => x.Items)
            .Include(x => x.Contracts)
            .Include(x => x.TenderSuppliers)
            .FirstOrDefaultAsync(x => x.ProzorroId == snapshot.ProzorroId, cancellationToken);

        if (tender is null)
        {
            tender = new Tender { ProzorroId = snapshot.ProzorroId };
            db.Tenders.Add(tender);
        }
        else
        {
            db.TenderItems.RemoveRange(tender.Items);
            db.Contracts.RemoveRange(tender.Contracts);
            db.TenderSuppliers.RemoveRange(tender.TenderSuppliers);
        }

        tender.DateCreated = snapshot.DateCreated;
        tender.Status = snapshot.Status;
        tender.ProcuringEntityName = snapshot.ProcuringEntityName;
        tender.ValueAmount = snapshot.ValueAmount;
        tender.RawJson = snapshot.RawJson;
        tender.ImportedAt = DateTimeOffset.UtcNow;

        tender.Items = snapshot.ClassificationIds
            .Select(id => new TenderItem { ClassificationId = id })
            .ToList();

        tender.Contracts = snapshot.ContractAmounts
            .Select(amount => new Contract { Amount = amount })
            .ToList();

        foreach (var supplierName in snapshot.SupplierNames)
        {
            var supplier = await db.Suppliers.FirstOrDefaultAsync(x => x.Name == supplierName, cancellationToken)
                ?? new Supplier { Name = supplierName };

            tender.TenderSuppliers.Add(new TenderSupplier
            {
                Tender = tender,
                Supplier = supplier
            });
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
