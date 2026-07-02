namespace Prozorro.Analytics.Api.Domain;

public sealed class TenderSupplier
{
    public long TenderId { get; set; }
    public Tender Tender { get; set; } = null!;
    public long SupplierId { get; set; }
    public Supplier Supplier { get; set; } = null!;
}
