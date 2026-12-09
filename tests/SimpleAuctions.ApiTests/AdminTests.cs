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
}