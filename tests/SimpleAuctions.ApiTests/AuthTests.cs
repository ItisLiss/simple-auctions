using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SimpleAuctions.ApiTests;

// API-tester för inloggning och utloggning (U6). Kräver ingen databas.
public class AuthTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
     // Karaktäriseringstest av U6: redan utloggad ger också 204. Automatiserad version av K06.
    [Fact]
    public async Task U6_Logout_when_not_logged_in_returns_204()
    {
        // Arrange: en ny klient har ingen sessionscookie, alltså är den utloggad
        var client = factory.CreateClient();

        // Act
        var response = await client.DeleteAsync("/api/auth/login");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }
}
