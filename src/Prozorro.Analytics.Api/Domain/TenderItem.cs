namespace Prozorro.Analytics.Api.Domain;

public sealed class TenderItem
{
    public long Id { get; set; }
    public long TenderId { get; set; }
    public string ClassificationId { get; set; } = string.Empty;
    public Tender Tender { get; set; } = null!;
}
