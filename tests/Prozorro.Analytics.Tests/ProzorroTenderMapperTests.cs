using System.Text.Json;
using Prozorro.Analytics.Api.Services;

namespace Prozorro.Analytics.Tests;

public sealed class ProzorroTenderMapperTests
{
    [Fact]
    public void TryMap_ReturnsSnapshot_WhenTenderMatchesTargetFilter()
    {
        using var document = JsonDocument.Parse("""
        {
          "data": {
            "id": "tender-1",
            "dateCreated": "2025-12-15T10:20:30+02:00",
            "status": "complete",
            "value": { "amount": 1200.50 },
            "procuringEntity": { "name": "City Buyer" },
            "items": [
              { "classification": { "id": "09310000-5" } }
            ],
            "contracts": [
              { "value": { "amount": 1000.00 } }
            ],
            "awards": [
              { "suppliers": [ { "name": "Energy Supplier" } ] }
            ]
          }
        }
        """);

        var snapshot = ProzorroTenderMapper.TryMap(document);

        Assert.NotNull(snapshot);
        Assert.Equal("tender-1", snapshot.ProzorroId);
        Assert.Equal("complete", snapshot.Status);
        Assert.Equal("City Buyer", snapshot.ProcuringEntityName);
        Assert.Equal(1200.50m, snapshot.ValueAmount);
        Assert.Equal(["09310000-5"], snapshot.ClassificationIds);
        Assert.Equal([1000.00m], snapshot.ContractAmounts);
        Assert.Equal(["Energy Supplier"], snapshot.SupplierNames);
    }

    [Fact]
    public void TryMap_ReturnsNull_WhenCpvDoesNotMatch()
    {
        using var document = JsonDocument.Parse("""
        {
          "data": {
            "id": "tender-2",
            "dateCreated": "2025-12-15T10:20:30Z",
            "status": "complete",
            "value": { "amount": 1200.50 },
            "procuringEntity": { "name": "City Buyer" },
            "items": [
              { "classification": { "id": "99999999-9" } }
            ]
          }
        }
        """);

        Assert.Null(ProzorroTenderMapper.TryMap(document));
    }

    [Fact]
    public void TryMap_ReturnsNull_WhenOptionalCollectionsAreMissingButFilterCannotMatch()
    {
        using var document = JsonDocument.Parse("""
        {
          "data": {
            "id": "tender-3",
            "dateCreated": "2025-12-15T10:20:30Z",
            "status": "complete",
            "value": { "amount": 1200.50 },
            "procuringEntity": { "name": "City Buyer" }
          }
        }
        """);

        Assert.Null(ProzorroTenderMapper.TryMap(document));
    }
}
