using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SimpleAuctions.ApiTests;

// API-tester för inloggning med e-post eller användarnamn (U9). Kräver databasen med seed-data.
public class LoginTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    // TDD: inloggning med användarnamn och rätt lösenord lyckas (U9).
    [Fact]
    public async Task U9_Login_with_username_returns_200()
    {
        // Arrange
        var client = factory.CreateClient();

        // Act: logga in som köparen med användarnamn i stället för e-post
        var response = await client.PostAsJsonAsync("/api/auth/login",
            new { username = "buyer", password = "DemoPassword123!" });

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}