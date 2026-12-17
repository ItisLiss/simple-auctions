using System.Text.Json;
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SimpleAuctions.ApiTests;

// API-tester för det som är öppet utan inloggning (U3). Kräver databasen med seed-data.
public class PublicAccessTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    // Karakteriseringstest: lista auktioner utan inloggning ger 200 (U3).
    [Fact]
    public async Task U3_List_auctions_when_not_logged_in_returns_200()
    {
        // Arrange: ny klient utan sessionscookie
        var client = factory.CreateClient();

        // Act: hämtar auktionslistan.
        var response = await client.GetAsync("/api/auctions");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // Karakteriseringstest: se en auktion utan inloggning ger 200 (U3).
    [Fact]
    public async Task U3_Get_auction_when_not_logged_in_returns_200()
    {
        // Arrange: ny klient utan sessionscookie
        var client = factory.CreateClient();

        // Act: hämtar auktion 1.
        var response = await client.GetAsync("/api/auctions/1");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var auction = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Jacket", auction.GetProperty("name").GetString());
    }

    // Karakteriseringstest: se budhistoriken utan inloggning ger 200 (U3).
    [Fact]
    public async Task U3_Get_bid_history_when_not_logged_in_returns_200()
    {
        // Arrange: ny klient utan sessionscookie
        var client = factory.CreateClient();

        // Act: hämtar budhistoriken.
        var response = await client.GetAsync("/api/auctions/1/bids");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var bids = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.NotEqual(0, bids.GetArrayLength());
    }
}