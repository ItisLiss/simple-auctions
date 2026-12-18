using Microsoft.Extensions.Configuration;
using MySqlConnector;
using SimpleAuctions.Models;
using SimpleAuctions.Repositories;

namespace SimpleAuctions.IntegrationTests;

// Integrationstester för AuctionRepository mot testdatabasen (SQL).
[Collection(DatabaseCollection.Name)]
public class AuctionRepositoryTests
{
    private static AuctionRepository CreateRepository()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:AuctionDatabase"] = TestDatabase.ConnectionString
            })
            .Build();
        return new AuctionRepository(configuration);
    }

    [Fact]
    public async Task Create_saves_description_start_price_start_time_and_category()
    {
        // Arrange: känd testdata, seller (id 1) och kategorin Other (id 5) finns i seed
        await TestDatabase.Reset();
        var repository = CreateRepository();
        var startTime = new DateTimeOffset(2030, 1, 1, 12, 0, 0, TimeSpan.Zero);
        var endTime = startTime.AddDays(7);

        // Act
        var auction = await repository.Create("Umbrella", "Black umbrella found on tram 2.", 25.00m,
            startTime, endTime, categoryId: 5, sellerId: 1);

        // Assert: läs raden direkt med SQL, inte via repositoryt som testas
        await using var connection = new MySqlConnection(TestDatabase.ConnectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            "SELECT description, start_price, start_time, category_id, seller_id FROM auctions WHERE id = @id;",
            connection);
        command.Parameters.AddWithValue("@id", auction.Id);
        await using var reader = await command.ExecuteReaderAsync();

        Assert.True(await reader.ReadAsync());
        Assert.Equal("Black umbrella found on tram 2.", reader.GetString("description"));
        Assert.Equal(25.00m, reader.GetDecimal("start_price"));
        Assert.Equal(startTime.UtcDateTime, reader.GetDateTime("start_time"));
        Assert.Equal(5, reader.GetInt32("category_id"));
        Assert.Equal(1, reader.GetInt32("seller_id"));
    }

    // Karakteriseringstest: en tid med offset lagras i UTC (A8).
    // Offset +02:00 behövs. Med offset 0 är UtcDateTime och DateTime samma värde, och då syns inte felet.
    [Fact]
    public async Task A8_Create_with_offset_stores_time_in_utc()
    {
        // Arrange: 12:00 i svensk sommartid (+02:00) är 10:00 UTC
        await TestDatabase.Reset();
        var repository = CreateRepository();
        var startTime = new DateTimeOffset(2030, 6, 1, 12, 0, 0, TimeSpan.FromHours(2));

        // Act
        var auction = await repository.Create("Umbrella", "Black umbrella found on tram 2.", 25.00m,
            startTime, startTime.AddDays(7), categoryId: 5, sellerId: 1);

        // Assert 1: raden i databasen har 10:00, läst direkt med SQL
        await using var connection = new MySqlConnection(TestDatabase.ConnectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand("SELECT start_time FROM auctions WHERE id = @id;", connection);
        command.Parameters.AddWithValue("@id", auction.Id);
        var stored = (DateTime)(await command.ExecuteScalarAsync())!;
        Assert.Equal(new DateTime(2030, 6, 1, 10, 0, 0), stored);

        // Assert 2: GetById ger samma tidpunkt, med offset 0 (UTC)
        var read = await repository.GetById(auction.Id);
        Assert.NotNull(read);
        Assert.Equal(startTime, read.StartTime);
        Assert.Equal(TimeSpan.Zero, read.StartTime.Offset);
    }

    [Fact]
    public async Task GetById_returns_description_start_price_start_time_and_category()
    {
        // Arrange: auktion 1 (Jacket) i seed är pågående, startade för en dag sedan och är inte avbruten
        await TestDatabase.Reset();
        var repository = CreateRepository();
        var now = DateTimeOffset.UtcNow;

        // Act
        var auction = await repository.GetById(1);

        // Assert
        Assert.NotNull(auction);
        Assert.Equal("Black winter jacket, size M. Found on bus 4.", auction.Description);
        Assert.Equal(100.00m, auction.StartPrice);
        Assert.Equal(1, auction.CategoryId);
        Assert.Null(auction.CancelledAt);
        // Seed sätter starttiden till "nu minus en dag" när Reset körs. En minuts marginal.
        Assert.InRange(auction.StartTime, now.AddDays(-1).AddMinutes(-1), now.AddDays(-1).AddMinutes(1));
        Assert.Equal(TimeSpan.Zero, auction.StartTime.Offset);
    }

    [Fact]
    public async Task GetById_returns_cancelled_at_for_cancelled_auction()
    {
        // Arrange: auktion 5 (Watch) i seed avbröts för en timme sedan (S5)
        await TestDatabase.Reset();
        var repository = CreateRepository();
        var now = DateTimeOffset.UtcNow;

        // Act
        var auction = await repository.GetById(5);

        // Assert
        Assert.NotNull(auction);
        Assert.NotNull(auction.CancelledAt);
        Assert.InRange(auction.CancelledAt.Value, now.AddHours(-1).AddMinutes(-1), now.AddHours(-1).AddMinutes(1));
    }

    // A6: auktionen tillhör en kategori ur den fasta listan (id 1–5 i seed)

    [Theory]
    [InlineData(1)] // Clothing, första i listan
    [InlineData(5)] // Other, sista i listan
    public async Task CategoryExists_returns_true_for_category_in_seed(int categoryId)
    {
        await TestDatabase.Reset();
        var repository = CreateRepository();

        Assert.True(await repository.CategoryExists(categoryId));
    }

    [Fact]
    public async Task GetBidSummaries_returns_highest_bid_and_count_for_auctions_with_bids()
    {
        // Seed: Jacket 3 bud (högst 120), Urn 3 (70), Christmas tree 2 (35), Watch 1 (300).
        // Auktioner utan bud finns inte med (F4, F8).
        await TestDatabase.Reset();
        var repository = CreateRepository();

        var summaries = (await repository.GetBidSummaries()).OrderBy(s => s.AuctionId).ToList();

        Assert.Equal(
            new List<BidSummary> { new(1, 120m, 3), new(3, 70m, 3), new(4, 35m, 2), new(5, 300m, 1) },
            summaries);
    }

    [Fact]
    public async Task GetCategoryIds_returns_the_categories_in_seed()
    {
        // Kategorierna 1–5 (A6) används för att kontrollera categoryId i listan (F3, F7)
        await TestDatabase.Reset();
        var repository = CreateRepository();

        Assert.Equal(new[] { 1, 2, 3, 4, 5 }, await repository.GetCategoryIds());
    }

    [Theory]
    [InlineData(0)]  // det värde ett utelämnat categoryId får
    [InlineData(6)]  // precis efter sista kategorin
    [InlineData(99)] // samma som L50
    public async Task CategoryExists_returns_false_for_unknown_category(int categoryId)
    {
        await TestDatabase.Reset();
        var repository = CreateRepository();

        Assert.False(await repository.CategoryExists(categoryId));
    }
}
