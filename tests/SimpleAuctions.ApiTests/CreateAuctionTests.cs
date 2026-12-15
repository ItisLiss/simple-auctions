using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SimpleAuctions.ApiTests;

// API-tester för att skapa auktion (A2, A3, A6). Kräver databasen med seed-data.
// Karakteriseringstester: koden finns redan. Varje test har visats kunna bli rött.
public class CreateAuctionTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    // Karakteriseringstest: startpris exakt 25,00 kr är godkänt (A3, nedre gräns).
    [Fact]
    public async Task A3_Start_price_at_minimum_returns_201()
    {
        // Arrange: logga in som säljare
        var client = factory.CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login",
            new { email = "seller@example.test", password = "DemoPassword123!" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        // Act: skapa en auktion med lägsta tillåtna startpris
        var response = await client.PostAsJsonAsync("/api/auctions", new
        {
            name = "API-test: lägsta startpris",
            description = "Skapad av CreateAuctionTests.",
            startPrice = 25.00m,
            endTime = DateTimeOffset.UtcNow.AddDays(7),
            categoryId = 1
        });

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }
}