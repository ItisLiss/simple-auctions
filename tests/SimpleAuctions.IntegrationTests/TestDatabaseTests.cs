using MySqlConnector;

namespace SimpleAuctions.IntegrationTests;

// Integrationstester för återställningen av testdatabasen. Kräver testdatabasen med schema (Database/script.sql).
[Collection(DatabaseCollection.Name)]
public class TestDatabaseTests
{
    [Fact]
    public async Task Reset_removes_extra_data_and_restores_seed()
    {
        // Arrange: återställ först, så att skyddet körs innan testet skriver något i databasen
        await TestDatabase.Reset();

        // Lägg in en auktion utöver seed, så att testet kan bli rött om Reset inte gör något
        await using var connection = new MySqlConnection(TestDatabase.ConnectionString);
        await connection.OpenAsync();
        await using (var insert = new MySqlCommand(
            """
            INSERT INTO auctions (name, description, start_price, start_time, end_time, seller_id, category_id)
            VALUES ('Extra', 'Added by the test', 25.00, UTC_TIMESTAMP(6), UTC_TIMESTAMP(6) + INTERVAL 1 DAY, 1, 5);
            """, connection))
        {
            await insert.ExecuteNonQueryAsync();
        }

        // Act
        await TestDatabase.Reset();

        // Assert: exakt de sju auktionerna från seed, och den extra är borta
        await using var count = new MySqlCommand("SELECT COUNT(*) FROM auctions;", connection);
        Assert.Equal(7, Convert.ToInt32(await count.ExecuteScalarAsync()));

        await using var extra = new MySqlCommand("SELECT COUNT(*) FROM auctions WHERE name = 'Extra';", connection);
        Assert.Equal(0, Convert.ToInt32(await extra.ExecuteScalarAsync()));
    }

    // Skyddet: utvecklingsdatabasen får aldrig tömmas av testerna
    [Fact]
    public void Reset_is_refused_for_development_database()
    {
        var connectionString = "Server=localhost;Database=simple_auctions;User ID=auctionuser;Password=kurslosenord";

        Assert.Throws<InvalidOperationException>(() => TestDatabase.EnsureSafeToReset(connectionString, isCi: false));
    }

    [Fact]
    public void Reset_is_allowed_for_test_database()
    {
        var connectionString = "Server=localhost;Database=simple_auctions_test;User ID=auctionuser;Password=kurslosenord";

        TestDatabase.EnsureSafeToReset(connectionString, isCi: false);
    }

    [Fact]
    public void Reset_is_allowed_in_ci()
    {
        var connectionString = "Server=127.0.0.1;Database=simple_auctions;User ID=auctionuser;Password=kurslosenord";

        TestDatabase.EnsureSafeToReset(connectionString, isCi: true);
    }
}
