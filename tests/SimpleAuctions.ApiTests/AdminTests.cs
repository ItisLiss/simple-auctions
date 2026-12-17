using System.Text.Json;
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SimpleAuctions.ApiTests;

// API-tester för admin (U4, U5). Kräver databasen med seed-data (Database/seed.sql)
public class AdminTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    // TDD: en användare som inte är admin får inte avbryta en auktion (U4, U5).
    [Fact]
    public async Task U5_Cancel_auction_as_non_admin_returns_403()
    {
        // Använder den faktiska databasen.
        var client = factory.CreateClient();
        // Klienten sparar cookien från inloggningen och skickar med den i nästa anrop.
        var login = await client.PostAsJsonAsync("/api/auth/login",
        // Samma body som i Postman, som ett anonymt objekt.
        new { email = "buyer@example.test", password = "DemoPassword123!" });
        // Om inloggningen misslyckas, t.ex. för att seed saknas, stannar testet här med ett tydligt fel i stället för att ge ett förvirrande svar senare. Det skyddar mot att testet blir rött av fel anledning.
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        // Act: försöker avbryta auktion 1
        var response = await client.PostAsync("/api/auctions/1/cancel", null);

        // Assert: 403 - inloggad men saknar behörighet
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    // TDD: admin som avbryter en auktion som inte finns får 404 (U5).
    [Fact]
    public async Task U5_Cancel_nonexistent_auction_as_admin_returns_404()
    {
        // Arrange: logga in som admin
        var client = factory.CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login",
            new { email = "admin@example.test", password = "DemoPassword123!" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        // Act: auktion 999999 finns inte
        var response = await client.PostAsync("/api/auctions/999999/cancel", null);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // TDD: admin kan inte avbryta en auktion som redan är avslutad (#3) eller avbruten (#5) (U5).
    [Theory]
    [InlineData(3)]
    [InlineData(5)]
    public async Task U5_Cancel_ended_or_cancelled_auction_returns_409_with_message(int auctionId)
    {
        // Arrange: logga in som admin
        var client = factory.CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login",
            new { email = "admin@example.test", password = "DemoPassword123!" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        // Act
        var response = await client.PostAsync($"/api/auctions/{auctionId}/cancel", null);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("This auction has already ended or been cancelled.", body.GetProperty("message").GetString());
    }

    // Karakteriseringstest: admin avbryter en pågående auktion. Svaret är 204, och auktionen får status Cancelled (U5, S5).
    // Testet skapar en egen auktion, så seed-datan ändras inte och testet kan köras flera gånger.
    [Fact]
    public async Task U5_Cancel_active_auction_as_admin_returns_204_and_status_cancelled()
    {
        // Arrange: seller skapar en auktion. Varje klient har sin egen inloggningscookie.
        var seller = factory.CreateClient();
        var sellerLogin = await seller.PostAsJsonAsync("/api/auth/login",
            new { email = "seller@example.test", password = "DemoPassword123!" });
        // Om inloggningen misslyckas, t.ex. för att seed saknas, stannar testet här med ett tydligt fel i stället för att ge ett förvirrande svar senare.
        Assert.Equal(HttpStatusCode.OK, sellerLogin.StatusCode);

        var created = await seller.PostAsJsonAsync("/api/auctions", new
        {
            name = "API-test: avbryts av admin",
            description = "Skapad av AdminTests.",
            startPrice = 100m,
            endTime = DateTimeOffset.UtcNow.AddDays(7),
            categoryId = 1
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        int auctionId = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();

        // Arrange: logga in som admin i en egen klient
        var admin = factory.CreateClient();
        var adminLogin = await admin.PostAsJsonAsync("/api/auth/login",
            new { email = "admin@example.test", password = "DemoPassword123!" });
        Assert.Equal(HttpStatusCode.OK, adminLogin.StatusCode);

        // Act: admin avbryter auktionen
        var response = await admin.PostAsync($"/api/auctions/{auctionId}/cancel", null);

        // Assert: 204, och auktionen är verkligen avbruten. Utan GET skulle testet bara kontrollera statuskoden.
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var auction = await admin.GetFromJsonAsync<JsonElement>($"/api/auctions/{auctionId}");
        Assert.Equal("Cancelled", auction.GetProperty("status").GetString());
        Assert.NotEqual(JsonValueKind.Null, auction.GetProperty("cancelledAt").ValueKind);
    }

    // Karakteriseringstest: admin kan inte sättas via API:et (U4).
    // En ny användare registreras med "isAdmin": true. Fältet ska ignoreras, så användaren får 403 när hen försöker avbryta.
    [Fact]
    public async Task U4_Register_with_isAdmin_true_does_not_give_admin()
    {
        // Arrange: registrera en ny användare som försöker göra sig själv till admin
        var client = factory.CreateClient();
        string username = "u4" + Guid.NewGuid().ToString("N")[..12];
        var register = await client.PostAsJsonAsync("/api/users", new
        {
            email = username + "@example.test",
            username,
            password = "DemoPassword123!",
            isAdmin = true
        });
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);

        var login = await client.PostAsJsonAsync("/api/auth/login",
            new { username, password = "DemoPassword123!" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        // Act: försöker avbryta en auktion som inte finns. En admin hade fått 404, någon som inte är admin får 403.
        var response = await client.PostAsync("/api/auctions/999999/cancel", null);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}