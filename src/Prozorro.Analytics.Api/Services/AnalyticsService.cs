using Microsoft.EntityFrameworkCore;
using Prozorro.Analytics.Api.Contracts;
using Prozorro.Analytics.Api.Data;

namespace Prozorro.Analytics.Api.Services;

public sealed class AnalyticsService(ProzorroDbContext db)
{
    public async Task<SavingsDto> GetTotalSavingsAsync(CancellationToken cancellationToken)
    {
        var total = await db.Tenders
            .GroupJoin(
                db.Contracts,
                tender => tender.Id,
                contract => contract.TenderId,
                (tender, contracts) => new
                {
                    tender.ValueAmount,
                    ContractAmount = contracts.Sum(contract => (decimal?)contract.Amount) ?? 0m
                })
            .Select(x => (decimal?)(x.ValueAmount - x.ContractAmount))
            .SumAsync(cancellationToken) ?? 0m;

        return new SavingsDto(total);
    }

    public async Task<IReadOnlyList<TopEntityDto>> GetTopProcurersAsync(int limit, CancellationToken cancellationToken)
    {
        limit = Math.Clamp(limit, 1, 100);

        var rows = await db.Contracts
            .Join(
                db.Tenders,
                contract => contract.TenderId,
                tender => tender.Id,
                (contract, tender) => new { tender.ProcuringEntityName, contract.Amount })
            .GroupBy(x => x.ProcuringEntityName)
            .Select(group => new { Name = group.Key, ContractAmount = group.Sum(x => x.Amount) })
            .OrderByDescending(x => x.ContractAmount)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return rows
            .Select(x => new TopEntityDto(x.Name, x.ContractAmount))
            .ToList();
    }

    public async Task<IReadOnlyList<TopEntityDto>> GetTopSuppliersAsync(int limit, CancellationToken cancellationToken)
    {
        limit = Math.Clamp(limit, 1, 100);

        var rows = await db.Database.SqlQuery<TopEntityRow>($"""
            SELECT
                supplier->>'name' AS "Name",
                SUM((contract->'value'->>'amount')::numeric) AS "ContractAmount"
            FROM tenders AS tender
            CROSS JOIN LATERAL jsonb_array_elements(tender.raw_json::jsonb->'contracts') AS contract
            JOIN LATERAL jsonb_array_elements(tender.raw_json::jsonb->'awards') AS award
                ON award->>'id' = contract->>'awardID'
            JOIN LATERAL jsonb_array_elements(award->'suppliers') AS supplier
                ON TRUE
            GROUP BY supplier->>'name'
            ORDER BY "ContractAmount" DESC
            LIMIT {limit}
            """)
            .ToListAsync(cancellationToken);

        return rows
            .Select(x => new TopEntityDto(x.Name, x.ContractAmount))
            .ToList();
    }

    private sealed class TopEntityRow
    {
        public string Name { get; set; } = string.Empty;
        public decimal ContractAmount { get; set; }
    }
}
