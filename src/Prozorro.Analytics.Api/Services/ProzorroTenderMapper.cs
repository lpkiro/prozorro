using System.Text.Json;

namespace Prozorro.Analytics.Api.Services;

internal static class ProzorroTenderMapper
{
    private const string TargetCpv = "09310000-5";
    private static readonly DateTime DateFrom = new(2025, 12, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime DateTo = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public static TenderSnapshot? TryMap(JsonDocument document)
    {
        if (!document.RootElement.TryGetProperty("data", out var data))
        {
            return null;
        }

        var id = JsonReader.GetString(data, "id");
        var status = JsonReader.GetString(data, "status") ?? string.Empty;
        var dateCreated = JsonReader.GetDateTime(data, "dateCreated");
        var valueAmount = data.TryGetProperty("value", out var value)
            ? JsonReader.GetDecimal(value, "amount")
            : 0m;
        var procuringEntityName = data.TryGetProperty("procuringEntity", out var procuringEntity)
            ? JsonReader.GetString(procuringEntity, "name") ?? string.Empty
            : string.Empty;

        if (string.IsNullOrWhiteSpace(id) || dateCreated is null)
        {
            return null;
        }

        var classificationIds = ReadClassificationIds(data);
        var contractAmounts = ReadContractAmounts(data);
        var suppliers = ReadSupplierNames(data);

        var matches = status.Equals("complete", StringComparison.OrdinalIgnoreCase)
            && dateCreated >= DateFrom
            && dateCreated < DateTo
            && classificationIds.Contains(TargetCpv, StringComparer.OrdinalIgnoreCase);

        if (!matches)
        {
            return null;
        }

        return new TenderSnapshot(
            id,
            dateCreated.Value,
            status,
            procuringEntityName,
            valueAmount,
            classificationIds,
            contractAmounts,
            suppliers,
            data.GetRawText());
    }

    private static List<string> ReadClassificationIds(JsonElement data)
    {
        var values = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (!data.TryGetProperty("items", out var items) || items.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        foreach (var item in items.EnumerateArray())
        {
            if (!item.TryGetProperty("classification", out var classification))
            {
                continue;
            }

            var id = JsonReader.GetString(classification, "id");
            if (!string.IsNullOrWhiteSpace(id))
            {
                values.Add(id);
            }
        }

        return values.ToList();
    }

    private static List<decimal> ReadContractAmounts(JsonElement data)
    {
        var values = new List<decimal>();

        if (!data.TryGetProperty("contracts", out var contracts) || contracts.ValueKind != JsonValueKind.Array)
        {
            return values;
        }

        foreach (var contract in contracts.EnumerateArray())
        {
            if (!contract.TryGetProperty("value", out var value))
            {
                continue;
            }

            var amount = JsonReader.GetDecimal(value, "amount");
            if (amount > 0)
            {
                values.Add(amount);
            }
        }

        return values;
    }

    private static List<string> ReadSupplierNames(JsonElement data)
    {
        var values = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (!data.TryGetProperty("awards", out var awards) || awards.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        foreach (var award in awards.EnumerateArray())
        {
            if (!award.TryGetProperty("suppliers", out var suppliers) || suppliers.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            foreach (var supplier in suppliers.EnumerateArray())
            {
                var name = JsonReader.GetString(supplier, "name");
                if (!string.IsNullOrWhiteSpace(name))
                {
                    values.Add(name.Trim());
                }
            }
        }

        return values.ToList();
    }
}

internal sealed record TenderSnapshot(
    string ProzorroId,
    DateTime DateCreated,
    string Status,
    string ProcuringEntityName,
    decimal ValueAmount,
    IReadOnlyList<string> ClassificationIds,
    IReadOnlyList<decimal> ContractAmounts,
    IReadOnlyList<string> SupplierNames,
    string RawJson);
