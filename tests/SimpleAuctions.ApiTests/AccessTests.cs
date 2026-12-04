using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SimpleAuctions.ApiTests;

// API-tester för nekad åtkomst. Kräver ingen databas.
public class AccessTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    // Karaktäriseringstest: bud utan inloggning ska nekas med 401.
    [Fact]
    public async Task Bid_when_not_logged_in_returns_401()
    {
        // Arrange: påhittad anslutningssträng, så att BidRepository kan skapas även i CI.
        // Endpointen svarar 401 innan databasen används.
        var client = factory
        .WithWebHostBuilder(b => b.UseSetting("ConnectionStrings:AuctionDatabase", "Server=fake;Database=fake"))
        .CreateClient();

        // Act: ny klient utan sessionscookie försöker lägga ett bud
        var response = await client.PostAsJsonAsync("/api/auctions/1/bids", new { amount = 100 });

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // Karaktäriseringstest: skapa auktion utan inloggning ska nekas med 401.
    [Fact]
    public async Task Create_auction_when_not_logged_in_returns_401()
    {
        // Arrange: påhittad anslutningssträng, så att AuctionRepository kan skapas även i CI.
        // Endpointen svarar 401 innan databasen används.
        var client = factory
        .WithWebHostBuilder(b => b.UseSetting("ConnectionStrings:AuctionDatabase", "Server=fake;Database=fake"))
        .CreateClient();

        // Act: ny klient utan sessionscookie försöker skapa en auktion med giltig data
        var response = await client.PostAsJsonAsync("/api/auctions", new { name = "Borttappat paraply", endTime = DateTimeOffset.UtcNow.AddDays(7) });

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}