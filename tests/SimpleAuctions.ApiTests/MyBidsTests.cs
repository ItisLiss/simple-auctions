using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SimpleAuctions.ApiTests;

// API-tester för Mina bud (U7). Kräver databasen med seed-data.
public class MyBidsTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    // TDD: en ny användare som budat på en auktion ser den i Mina bud, med sitt bud och att hen leder (U7).
    // Egen auktion och ny användare, så att andra testers bud inte påverkar resultatet.
    [Fact]
    public async Task U7_My_bids_shows_auction_with_own_bid_and_leading()
    {
        // Arrange: seller skapar en auktion
        var seller = factory.CreateClient();
        var sellerLogin = await seller.PostAsJsonAsync("/api/auth/login",
            new { email = "seller@example.test", password = "DemoPassword123!" });
        Assert.Equal(HttpStatusCode.OK, sellerLogin.StatusCode);
        var created = await seller.PostAsJsonAsync("/api/auctions", new
        {
            name = "API-test: mina bud",
            description = "Skapad av MyBidsTests.",
            startPrice = 100m,
            endTime = DateTimeOffset.UtcNow.AddDays(7),
            categoryId = 1
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        int auctionId = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();

        // Arrange: en ny användare registrerar sig, loggar in och budar startpriset
        var buyer = factory.CreateClient();
        string username = "u7" + Guid.NewGuid().ToString("N")[..12];
        var register = await buyer.PostAsJsonAsync("/api/users",
            new { email = username + "@example.test", username, password = "DemoPassword123!" });
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);
        var login = await buyer.PostAsJsonAsync("/api/auth/login",
            new { username, password = "DemoPassword123!" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var bid = await buyer.PostAsJsonAsync($"/api/auctions/{auctionId}/bids", new { amount = 100m });
        Assert.Equal(HttpStatusCode.Created, bid.StatusCode);

        // Act
        var response = await buyer.GetAsync("/api/users/me/bids");

        // Assert: en rad, med auktionen, budet och att användaren leder
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var myBids = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, myBids.GetArrayLength());
        var row = myBids[0];
        Assert.Equal(auctionId, row.GetProperty("auctionId").GetInt32());
        Assert.Equal(100m, row.GetProperty("myHighestBid").GetDecimal());
        Assert.Equal("Active", row.GetProperty("status").GetString());
        Assert.Equal("Leading", row.GetProperty("result").GetString());
    }
}
