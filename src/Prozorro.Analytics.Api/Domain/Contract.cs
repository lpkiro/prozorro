namespace Prozorro.Analytics.Api.Domain;

public sealed class Contract
{
    public long Id { get; set; }
    public long TenderId { get; set; }
    public decimal Amount { get; set; }
    public Tender Tender { get; set; } = null!;
}
