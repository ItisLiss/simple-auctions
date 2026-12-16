using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SimpleAuctions.ApiTests;

// API-tester för egna auktioner (E3, E7). Kräver databasen med seed-data.
// Karakteriseringstester: koden finns redan (#59). Varje test har visats kunna bli rött.
public class MyAuctionsTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    // Karakteriseringstest: listan visar bara den inloggades egna auktioner (E3).
    // En ny användare används, eftersom alla auktioner i seed tillhör seller.
    // Då skulle testet vara grönt även utan säljarfiltret.
    [Fact]
    public async Task E3_My_auctions_shows_only_own_auctions()
    {
        // Arrange: ny användare som skapar en auktion
        var client = await RegisterAndLogin();
        var created = await client.PostAsJsonAsync("/api/auctions", new
        {
            name = "API-test: egen auktion",
            description = "Skapad av MyAuctionsTests.",
            startPrice = 100m,
            endTime = DateTimeOffset.UtcNow.AddDays(7),
            categoryId = 1
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        int auctionId = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();

        // Act
        var response = await client.GetAsync("/api/users/me/auctions");

        // Assert: exakt den egna auktionen, inga av seeds auktioner
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var ids = (await response.Content.ReadFromJsonAsync<JsonElement>())
            .EnumerateArray()
            .Select(a => a.GetProperty("id").GetInt32())
            .ToArray();
        Assert.Equal(new[] { auctionId }, ids);
    }

    // Karakteriseringstest: en användare utan auktioner får 200 med en tom lista, inte 404 (E7).
    // En ny användare används, så att inga andra tester kan ha skapat auktioner åt den.
    [Fact]
    public async Task E7_User_without_auctions_gets_empty_list()
    {
        // Arrange: ny användare som inte har skapat några auktioner
        var client = await RegisterAndLogin();

        // Act
        var response = await client.GetAsync("/api/users/me/auctions");

        // Assert: 200 och en tom lista
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var auctions = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(JsonValueKind.Array, auctions.ValueKind);
        Assert.Empty(auctions.EnumerateArray());
    }
    
    // Registrerar en ny användare med unikt namn och loggar in.
    // Stoppar testet direkt om något steg misslyckas, så att det inte blir rött av fel anledning.
    private async Task<HttpClient> RegisterAndLogin()
    {
        var client = factory.CreateClient();
        string id = Guid.NewGuid().ToString("N")[..12];

        var register = await client.PostAsJsonAsync("/api/users",
            new { email = $"{id}@example.test", username = $"user{id}", password = "DemoPassword123!" });
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);

        var login = await client.PostAsJsonAsync("/api/auth/login",
            new { username = $"user{id}", password = "DemoPassword123!" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        return client;
    }
}