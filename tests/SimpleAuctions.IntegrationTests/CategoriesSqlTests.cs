using MySqlConnector;

namespace SimpleAuctions.IntegrationTests;

// Integrationstest för Database/categories.sql, som deployen kör mot produktionsdatabasen
// i stället för seed.sql. Den ska ge de fem kategorierna (A6) och tåla att köras om.
[Collection(DatabaseCollection.Name)]
public class CategoriesSqlTests
{
    [Fact]
    public async Task Categories_sql_can_run_twice_and_gives_the_five_categories()
    {
        // Arrange: känd testdata, sedan tomt i categories som i en ny produktionsdatabas.
        // Bud och auktioner raderas först, eftersom de pekar på kategorierna.
        await TestDatabase.Reset();
        await using var connection = new MySqlConnection(TestDatabase.ConnectionString);
        await connection.OpenAsync();
        await using (var delete = new MySqlCommand(
            "DELETE FROM bids; DELETE FROM auctions; DELETE FROM categories;", connection))
        {
            await delete.ExecuteNonQueryAsync();
        }

        // Act: två gånger, som vid två deployer i rad
        await TestDatabase.RunSqlFile("categories.sql");
        await TestDatabase.RunSqlFile("categories.sql");

        // Assert: exakt de fem kategorierna, samma id och namn som i seed.sql
        await using var select = new MySqlCommand("SELECT id, name FROM categories ORDER BY id;", connection);
        await using var reader = await select.ExecuteReaderAsync();
        var categories = new List<string>();
        while (await reader.ReadAsync())
            categories.Add($"{reader.GetInt32(0)} {reader.GetString(1)}");

        Assert.Equal(new[] { "1 Clothing", "2 Accessories", "3 Furniture", "4 Electronics", "5 Other" }, categories);
    }
}
