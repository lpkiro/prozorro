namespace Prozorro.Analytics.Api.Domain;

public sealed class Tender
{
    public long Id { get; set; }
    public string ProzorroId { get; set; } = string.Empty;
    public DateTime DateCreated { get; set; }
    public string Status { get; set; } = string.Empty;
    public string ProcuringEntityName { get; set; } = string.Empty;
    public decimal ValueAmount { get; set; }
    public string RawJson { get; set; } = "{}";
    public DateTimeOffset ImportedAt { get; set; } = DateTimeOffset.UtcNow;

    public List<TenderItem> Items { get; set; } = [];
    public List<Contract> Contracts { get; set; } = [];
    public List<TenderSupplier> TenderSuppliers { get; set; } = [];
}
