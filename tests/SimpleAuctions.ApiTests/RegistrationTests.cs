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

    // TDD: användarnamn med 3 tecken avvisas (U8).
    [Fact]
    public async Task U8_Register_with_too_short_username_returns_400()
    {
        // Arrange
        var client = factory.CreateClient();
        string id = UniqueId();

        // Act
        var response = await client.PostAsJsonAsync("/api/users",
            new { email = $"{id}@example.test", username = "abc", password = "DemoPassword123!" });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // TDD: användarnamn med 51 tecken avvisas (U8).
    [Fact]
    public async Task U8_Register_with_too_long_username_returns_400()
    {
        // Arrange
        var client = factory.CreateClient();
        string id = UniqueId();
        string username = $"user{id}".PadRight(51, 'a');

        // Act
        var response = await client.PostAsJsonAsync("/api/users",
            new { email = $"{id}@example.test", username, password = "DemoPassword123!" });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // TDD: användarnamn med @ avvisas, så att det inte kan förväxlas med en e-postadress (U8).
    [Fact]
    public async Task U8_Register_with_at_sign_in_username_returns_400()
    {
        // Arrange
        var client = factory.CreateClient();
        string id = UniqueId();

        // Act
        var response = await client.PostAsJsonAsync("/api/users",
            new { email = $"{id}@example.test", username = $"kim@{id}", password = "DemoPassword123!" });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // Karakteriseringstester: skrivna efter koden, bekräftar kantfallen i auktionsregler.md (U8).
    [Theory]
    [InlineData("kim larsson")]
    [InlineData("kim!")]
    [InlineData("kim😀kim")]
    public async Task U8_Register_with_invalid_characters_returns_400(string username)
    {
        var client = factory.CreateClient();
        string id = UniqueId();

        var response = await client.PostAsJsonAsync("/api/users",
            new { email = $"{id}@example.test", username, password = "DemoPassword123!" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

        [Fact]
    public async Task U8_Register_with_allowed_special_characters_returns_201()
    {
        var client = factory.CreateClient();
        string id = UniqueId();

        var response = await client.PostAsJsonAsync("/api/users",
            new { email = $"{id}@example.test", username = $"anna-maria.ö_{id}", password = "DemoPassword123!" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task U8_Register_with_exactly_4_characters_returns_201()
    {
        var client = factory.CreateClient();
        string id = UniqueId();

        var response = await client.PostAsJsonAsync("/api/users",
            new { email = $"{id}@example.test", username = id[..4], password = "DemoPassword123!" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task U8_Register_with_exactly_50_characters_returns_201()
    {
        var client = factory.CreateClient();
        string id = UniqueId();

        var response = await client.PostAsJsonAsync("/api/users",
            new { email = $"{id}@example.test", username = $"user{id}".PadRight(50, 'a'), password = "DemoPassword123!" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }
}