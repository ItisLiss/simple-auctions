using System.Globalization;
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
        var client = await LoginAsSeller();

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

    // Inloggad säljare. Stoppar testet direkt om inloggningen misslyckas.
    private async Task<HttpClient> LoginAsSeller()
    {
        var client = factory.CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login",
            new { email = "seller@example.test", password = "DemoPassword123!" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        return client;
    }

    // Karakteriseringstest: startpris precis under gränsen och med tre decimaler avvisas (A3).
    [Theory]
    [InlineData("24.99")]  // ett öre under lägsta startpris
    [InlineData("25.001")] // tre decimaler
    public async Task A3_Invalid_start_price_returns_400(string startPrice)
    {
        // Arrange
        var client = await LoginAsSeller();

        // Act
        var response = await client.PostAsJsonAsync("/api/auctions", new
        {
            name = "API-test: ogiltigt startpris",
            description = "Skapad av CreateAuctionTests.",
            startPrice = decimal.Parse(startPrice, CultureInfo.InvariantCulture),
            endTime = DateTimeOffset.UtcNow.AddDays(7),
            categoryId = 1
        });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}