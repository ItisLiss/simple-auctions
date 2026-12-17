using System.Text.Json;
using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SimpleAuctions.ApiTests;

// API-tester för att skapa auktion (A1, A2, A3, A6). Kräver databasen med seed-data.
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

    // Karakteriseringstest: auktion utan beskrivning avvisas med meddelande (A2, L49).
    [Fact]
    public async Task A2_Missing_description_returns_400_with_message()
    {
        // Arrange
        var client = await LoginAsSeller();

        // Act: ingen description i JSON, så den blir null i API:et
        var response = await client.PostAsJsonAsync("/api/auctions", new
        {
            name = "API-test: utan beskrivning",
            startPrice = 100m,
            endTime = DateTimeOffset.UtcNow.AddDays(7),
            categoryId = 1
        });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Description is required.", body.GetProperty("message").GetString());
    }

    // Karakteriseringstest: beskrivning med 2001 tecken, ett över gränsen, avvisas (A2).
    [Fact]
    public async Task A2_Description_above_maximum_length_returns_400()
    {
        // Arrange
        var client = await LoginAsSeller();

        // Act
        var response = await client.PostAsJsonAsync("/api/auctions", new
        {
            name = "API-test: för lång beskrivning",
            description = new string('a', 2001),
            startPrice = 100m,
            endTime = DateTimeOffset.UtcNow.AddDays(7),
            categoryId = 1
        });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // Karakteriseringstest: kategori som inte finns avvisas med meddelande (A6, L50).
    [Fact]
    public async Task A6_Unknown_category_returns_400_with_message()
    {
        // Arrange
        var client = await LoginAsSeller();

        // Act
        var response = await client.PostAsJsonAsync("/api/auctions", new
        {
            name = "API-test: okänd kategori",
            description = "Skapad av CreateAuctionTests.",
            startPrice = 100m,
            endTime = DateTimeOffset.UtcNow.AddDays(7),
            categoryId = 99
        });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Unknown category.", body.GetProperty("message").GetString());
    }

    // Karakteriseringstest: saknat, tomt eller bara blanksteg i namnet avvisas med meddelande (A1, L104).
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task A1_Missing_or_empty_name_returns_400_with_message(string? name)
    {
        // Arrange
        var client = await LoginAsSeller();

        // Act: null blir "name": null i JSON
        var response = await client.PostAsJsonAsync("/api/auctions", new
        {
            name,
            description = "Skapad av CreateAuctionTests.",
            startPrice = 100m,
            endTime = DateTimeOffset.UtcNow.AddDays(7),
            categoryId = 1
        });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Name is required.", body.GetProperty("message").GetString());
    }

    // Karakteriseringstest: namn med 201 tecken, ett över gränsen, avvisas med meddelande (A1, L105).
    [Fact]
    public async Task A1_Name_above_maximum_length_returns_400_with_message()
    {
        // Arrange
        var client = await LoginAsSeller();

        // Act
        var response = await client.PostAsJsonAsync("/api/auctions", new
        {
            name = new string('a', 201),
            description = "Skapad av CreateAuctionTests.",
            startPrice = 100m,
            endTime = DateTimeOffset.UtcNow.AddDays(7),
            categoryId = 1
        });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Name must be at most 200 characters.", body.GetProperty("message").GetString());
    }

    // Karakteriseringstest: 200 tecken med blanksteg runt godkänns och sparas trimmat (A1, L106).
    // Blankstegen räknas inte. Namnet kan inte börja med "API-test:", eftersom längden måste vara exakt 200.
    [Fact]
    public async Task A1_Name_at_maximum_length_with_spaces_around_returns_201_trimmed()
    {
        // Arrange
        var client = await LoginAsSeller();
        string name = new('a', 200);

        // Act: två blanksteg på varje sida, 204 tecken totalt
        var response = await client.PostAsJsonAsync("/api/auctions", new
        {
            name = "  " + name + "  ",
            description = "Skapad av CreateAuctionTests.",
            startPrice = 100m,
            endTime = DateTimeOffset.UtcNow.AddDays(7),
            categoryId = 1
        });

        // Assert: skapad, och sparad utan blanksteg runt
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(name, body.GetProperty("name").GetString());
    }

    // Karakteriseringstest: en köpare som inte är säljare får också skapa en auktion (U2).
    [Fact]
    public async Task U2_Buyer_can_create_auction_returns_201()
    {
        // Arrange: logga in som köpare
        var client = factory.CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login",
            new { email = "buyer@example.test", password = "DemoPassword123!" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        // Act: skapa en auktion som köpare
        var response = await client.PostAsJsonAsync("/api/auctions", new
        {
            name = "API-test: köpare skapar",
            description = "Skapad av CreateAuctionTests.",
            startPrice = 100m,
            endTime = DateTimeOffset.UtcNow.AddDays(7),
            categoryId = 1
        });

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }
}