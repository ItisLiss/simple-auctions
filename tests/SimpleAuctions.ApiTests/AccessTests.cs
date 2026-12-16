using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SimpleAuctions.ApiTests;

// API-tester för nekad åtkomst. Kräver ingen databas.
public class AccessTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{

    // Karaktäriseringstest: hämta inloggad användare utan inloggning ska nekas med 401 (U6).
    // Automatiserad version av K05 steg 4.
    [Fact]
    public async Task U6_Get_current_user_when_not_logged_in_returns_401()
    {
        // Arrange: ny klient utan sessionscookie
        var client = CreateClientWithFakeDatabase();

        // Act: försöker hämta inloggad användare
        var response = await client.GetAsync("/api/auth/login");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // Karaktäriseringstest: hämta en användare utan inloggning ska nekas med 401.
    [Fact]
    public async Task Get_user_when_not_logged_in_returns_401()
    {
        // Arrange: ny klient utan sessionscookie
        var client = CreateClientWithFakeDatabase();

        // Act: försöker hämta användare 1
        var response = await client.GetAsync("/api/users/1");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // Karaktäriseringstest: bud utan inloggning ska nekas med 401.
    [Fact]
    public async Task Bid_when_not_logged_in_returns_401()
    {
        // Arrange: ny klient utan sessionscookie
        var client = CreateClientWithFakeDatabase();

        // Act: försöker lägga ett bud
        var response = await client.PostAsJsonAsync("/api/auctions/1/bids", new { amount = 100 });

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // Karaktäriseringstest: skapa auktion utan inloggning ska nekas med 401.
    [Fact]
    public async Task Create_auction_when_not_logged_in_returns_401()
    {
        // Arrange: ny klient utan sessionscookie
        var client = CreateClientWithFakeDatabase();

        // Act: försöker skapa en auktion med giltig data
        var response = await client.PostAsJsonAsync("/api/auctions", new { name = "Borttappat paraply", endTime = DateTimeOffset.UtcNow.AddDays(7) });

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // TDD: mina bud utan inloggning ska nekas med 401 (U7).
    [Fact]
    public async Task U7_My_bids_when_not_logged_in_returns_401()
    {
        // Arrange: ny klient utan sessionscookie
        var client = CreateClientWithFakeDatabase();

        // Act: försöker hämta mina bud
        var response = await client.GetAsync("/api/users/me/bids");
        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // TDD: avbryta auktion utan inloggning ska nekas med 401 (U5).
    [Fact]
    public async Task U5_Cancel_auction_when_not_logged_in_returns_401()
    {
        // Arrange: ny klient utan sessionscookie
        var client = CreateClientWithFakeDatabase();
        // Act: försöker avbryta auktion 1
        var response = await client.PostAsync("/api/auctions/1/cancel", null);
        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // Karaktäriseringstest: mina auktioner utan inloggning ska nekas med 401 (E2)
    [Fact]
    public async Task E2_My_auctions_when_not_logged_in_returns_401()
    {
        // Arrange: ny klient utan sessionscookie
        var client = CreateClientWithFakeDatabase();

        // Act: försöker hämta mina auktioner
        var response = await client.GetAsync("/api/users/me/auctions");
        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // Hjälpmetod: skapar en klient med påhittad anslutningssträng, så att repositories kan skapas även i CI.
    // Anslutningen används aldrig, eftersom endpointerna svarar 401 innan databasen anropas.
    private HttpClient CreateClientWithFakeDatabase() =>
        factory
            .WithWebHostBuilder(b => b.UseSetting("ConnectionStrings:AuctionDatabase", "Server=fake;Database=fake"))
            .CreateClient();
}
