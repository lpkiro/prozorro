namespace Prozorro.Analytics.Api.Domain;

public sealed class Supplier
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public List<TenderSupplier> TenderSuppliers { get; set; } = [];
}
