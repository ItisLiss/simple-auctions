using Microsoft.Extensions.Configuration;
using MySqlConnector;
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
}
