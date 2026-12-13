using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SimpleAuctions.ApiTests;

public class BidTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private async Task<HttpClient> LoginAs(string email)
    {
        var client = factory.CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login",
            new { email, password = "DemoPassword123!" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        return client;
    }

    [Fact]
    public async Task B3_Seller_bid_on_own_auction_returns_403()
    {
        var client = await LoginAs("seller@example.test");

        var response = await client.PostAsJsonAsync("/api/auctions/1/bids", new { amount = 200 });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task B2_Bid_on_ended_auction_returns_409()
    {
        var client = await LoginAs("buyer2@example.test");

        var response = await client.PostAsJsonAsync("/api/auctions/3/bids", new { amount = 100 });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task B8_Leader_raising_own_bid_returns_409()
    {
        var client = await LoginAs("buyer@example.test");

        var response = await client.PostAsJsonAsync("/api/auctions/1/bids", new { amount = 200 });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task B6_Bid_below_highest_bid_plus_10_returns_409()
    {
        var client = await LoginAs("buyer2@example.test");

        var response = await client.PostAsJsonAsync("/api/auctions/1/bids", new { amount = 125 });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task B5_First_bid_below_start_price_returns_409()
    {
        var client = await LoginAs("buyer@example.test");

        var response = await client.PostAsJsonAsync("/api/auctions/7/bids", new { amount = 24.99 });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }
}