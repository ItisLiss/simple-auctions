using Microsoft.Extensions.Configuration;
using SimpleAuctions.Repositories;

namespace SimpleAuctions.IntegrationTests;

// Integrationstester för BidRepository mot testdatabasen (SQL).
[Collection(DatabaseCollection.Name)]
public class BidRepositoryTests
{
    private static BidRepository CreateRepository()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:AuctionDatabase"] = TestDatabase.ConnectionString
            })
            .Build();
        return new BidRepository(configuration);
    }

    // TDD: buyer (id 2) har budat på fyra auktioner i seed. Varje auktion visas en gång,
    // med buyers högsta bud, och senaste budet först (U7).
    [Fact]
    public async Task U7_GetByBuyer_returns_one_row_per_auction_with_highest_own_bid_latest_first()
    {
        // Arrange: känd testdata från seed
        await TestDatabase.Reset();
        var repository = CreateRepository();

        // Act
        var myBids = await repository.GetByBuyer(2);

        // Assert: ordning efter buyers senaste bud (2 h, 1 dag, 5 dagar och 9 dagar sedan)
        Assert.Equal(["Jacket", "Watch", "Urn", "Christmas tree"], myBids.Select(b => b.AuctionName));
        // Jacket visas en gång med 120, fast buyer också budade 100
        Assert.Equal([120.00m, 300.00m, 70.00m, 25.00m], myBids.Select(b => b.MyHighestBid));
        // Vem som har högsta budet på auktionen: buyer överallt utom på Christmas tree (buyer2)
        Assert.Equal([2, 2, 2, 3], myBids.Select(b => b.HighestBidderId));
    }
}
