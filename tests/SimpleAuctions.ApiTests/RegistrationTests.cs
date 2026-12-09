using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SimpleAuctions.ApiTests;

// API-tester för registrering med e-post, användarnamn och lösenord (U1, U8). Kräver databasen.
public class RegistrationTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    // Unika värden varje körning, så att testet inte krockar med användare från tidigare körningar.
    private static string UniqueId() => Guid.NewGuid().ToString("N")[..12];

    // TDD: registrering med e-post, användarnamn och lösenord lyckas (U1).
    [Fact]
    public async Task U1_Register_with_username_returns_201()
    {
        // Arrange
        var client = factory.CreateClient();
        string id = UniqueId();

        // Act
        var response = await client.PostAsJsonAsync("/api/users",
            new { email = $"{id}@example.test", username = $"user{id}", password = "DemoPassword123!" });

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }
}