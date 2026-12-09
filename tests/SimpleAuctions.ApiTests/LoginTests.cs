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
    
    // Karakteriseringstester: skrivna efter koden, bekräftar kantfallen i auktionsregler.md (U9).
    [Fact]
    public async Task U9_Login_with_username_in_other_case_returns_200()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login",
            new { username = "Buyer", password = "DemoPassword123!" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task U9_Login_with_username_with_spaces_returns_200()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login",
            new { username = " buyer ", password = "DemoPassword123!" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task U9_Login_with_unknown_username_returns_401()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login",
            new { username = "finnsinte", password = "DemoPassword123!" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task U9_Login_with_username_and_wrong_password_returns_401()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login",
            new { username = "buyer", password = "FelLosenord123!" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task U9_Login_without_email_and_username_returns_400()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login",
            new { password = "DemoPassword123!" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}