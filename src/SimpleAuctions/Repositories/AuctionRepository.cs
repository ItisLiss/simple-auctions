using MySqlConnector;
using SimpleAuctions.Models;

namespace SimpleAuctions.Repositories;

public class AuctionRepository(IConfiguration configuration) : IAuctionReader
{
    private readonly string connectionString = configuration.GetConnectionString("AuctionDatabase")
        ?? throw new InvalidOperationException("Missing ConnectionStrings:AuctionDatabase.");

    public async Task<List<Auction>> GetAll()
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            $"SELECT {Columns} FROM auctions ORDER BY id;", connection);
        await using var reader = await command.ExecuteReaderAsync();
        List<Auction> auctions = [];
        while (await reader.ReadAsync())
            auctions.Add(ReadAuction(reader));
        return auctions;
    }

    public async Task<Auction?> GetById(int id)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            $"SELECT {Columns} FROM auctions WHERE id = @id;", connection);
        command.Parameters.AddWithValue("@id", id);
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? ReadAuction(reader) : null;
    }

    public async Task<Auction> Create(string name, string description, decimal startPrice,
        DateTimeOffset startTime, DateTimeOffset endTime, int categoryId, int sellerId)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand("""
            INSERT INTO auctions (name, description, start_price, start_time, end_time, seller_id, category_id)
            VALUES (@name, @description, @startPrice, @start, @end, @seller, @category);
            """, connection);
        command.Parameters.AddWithValue("@name", name);
        command.Parameters.AddWithValue("@description", description);
        command.Parameters.AddWithValue("@startPrice", startPrice);
        // Tiderna lagras i UTC (A8)
        command.Parameters.AddWithValue("@start", startTime.UtcDateTime);
        command.Parameters.AddWithValue("@end", endTime.UtcDateTime);
        command.Parameters.AddWithValue("@category", categoryId);
        command.Parameters.AddWithValue("@seller", sellerId);
        await command.ExecuteNonQueryAsync();
        return new Auction(checked((int)command.LastInsertedId), name, description, startPrice,
            startTime.ToUniversalTime(), endTime.ToUniversalTime(), null, sellerId, categoryId);
    }

    // A6: kategorierna finns i tabellen categories, som är facit för den fasta listan.
    public async Task<List<BidSummary>> GetBidSummaries()
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        // En rad per auktion som har bud. Auktioner utan bud kommer inte med.
        await using var command = new MySqlCommand(
            "SELECT auction_id, MAX(amount), COUNT(*) FROM bids GROUP BY auction_id;", connection);
        await using var reader = await command.ExecuteReaderAsync();
        var summaries = new List<BidSummary>();
        while (await reader.ReadAsync())
            summaries.Add(new BidSummary(reader.GetInt32(0), reader.GetDecimal(1), Convert.ToInt32(reader.GetInt64(2))));
        return summaries;
    }

    public async Task<List<int>> GetCategoryIds()
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand("SELECT id FROM categories ORDER BY id;", connection);
        await using var reader = await command.ExecuteReaderAsync();
        var ids = new List<int>();
        while (await reader.ReadAsync())
            ids.Add(reader.GetInt32(0));
        return ids;
    }

    public async Task<bool> CategoryExists(int categoryId)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            "SELECT COUNT(*) FROM categories WHERE id = @id;", connection);
        command.Parameters.AddWithValue("@id", categoryId);
        return Convert.ToInt32(await command.ExecuteScalarAsync()) == 1;
    }

    // Avbryter auktionen om den inte redan är avslutad eller avbruten (U5, S5).
    // Returnerar false om ingen rad ändrades.
    public async Task<bool> Cancel(int id)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand("""
            UPDATE auctions SET cancelled_at = UTC_TIMESTAMP(6)
            WHERE id = @id AND cancelled_at IS NULL AND end_time > UTC_TIMESTAMP(6);
            """, connection);
        command.Parameters.AddWithValue("@id", id);
        return await command.ExecuteNonQueryAsync() == 1;
    }
    
    // Kolumnerna som SELECT-satserna ovan hämtar
    private const string Columns =
        "id, name, description, start_price, start_time, end_time, cancelled_at, seller_id, category_id";

    private static Auction ReadAuction(MySqlDataReader reader) => new(
        reader.GetInt32("id"),
        reader.GetString("name"),
        reader.GetString("description"),
        reader.GetDecimal("start_price"),
        ReadUtc(reader, "start_time"),
        ReadUtc(reader, "end_time"),
        reader.IsDBNull(reader.GetOrdinal("cancelled_at")) ? null : ReadUtc(reader, "cancelled_at"),
        reader.GetInt32("seller_id"),
        reader.GetInt32("category_id"));

    // Tiderna lagras i UTC (A8), men MySQL skickar dem utan tidszon
    private static DateTimeOffset ReadUtc(MySqlDataReader reader, string column) =>
        new(DateTime.SpecifyKind(reader.GetDateTime(column), DateTimeKind.Utc));
}
