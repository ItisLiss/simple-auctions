using MySqlConnector;
using SimpleAuctions.Models;
using SimpleAuctions.Rules;

namespace SimpleAuctions.Repositories;

public class BidRepository(IConfiguration configuration)
{
    private readonly string connectionString = configuration.GetConnectionString("AuctionDatabase")
        ?? throw new InvalidOperationException("Missing ConnectionStrings:AuctionDatabase.");

    public async Task<List<Bid>> GetByAuction(int auctionId)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand("""
            SELECT id, amount, time, buyer_id, auction_id FROM bids
            WHERE auction_id = @auction ORDER BY amount DESC, id;
            """, connection);
        command.Parameters.AddWithValue("@auction", auctionId);
        await using var reader = await command.ExecuteReaderAsync();
        List<Bid> bids = [];
        while (await reader.ReadAsync())
            bids.Add(new Bid(reader.GetInt32("id"), reader.GetDecimal("amount"),
                ToUtc(reader.GetDateTime("time")),
                reader.GetInt32("buyer_id"), reader.GetInt32("auction_id")));
        return bids;
    }

    // Mina bud (U7): en rad per auktion som användaren har budat på.
    public async Task<List<MyBid>> GetByBuyer(int buyerId)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand("""
            SELECT a.id, a.name, a.start_time, a.end_time, a.cancelled_at,
                MAX(b.amount) AS my_highest_bid,
                MAX(b.time) AS my_latest_bid,
                (SELECT h.buyer_id FROM bids h WHERE h.auction_id = a.id
                    ORDER BY h.amount DESC, h.id LIMIT 1) AS highest_bidder_id
            FROM bids b
            JOIN auctions a ON a.id = b.auction_id
            WHERE b.buyer_id = @buyer
            GROUP BY a.id, a.name, a.start_time, a.end_time, a.cancelled_at
            ORDER BY my_latest_bid DESC;
            """, connection);
        command.Parameters.AddWithValue("@buyer", buyerId);
        await using var reader = await command.ExecuteReaderAsync();
        List<MyBid> myBids = [];
        while (await reader.ReadAsync())
            myBids.Add(new MyBid(
                reader.GetInt32("id"),
                reader.GetString("name"),
                ToUtc(reader.GetDateTime("start_time")),
                ToUtc(reader.GetDateTime("end_time")),
                reader.IsDBNull(reader.GetOrdinal("cancelled_at")) ? null : ToUtc(reader.GetDateTime("cancelled_at")),
                reader.GetDecimal("my_highest_bid"),
                ToUtc(reader.GetDateTime("my_latest_bid")),
                reader.GetInt32("highest_bidder_id")));
        return myBids;
    }

    public async Task<(Bid? Bid, string? Error, int StatusCode)> Create(int auctionId, decimal amount, int buyerId)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();

        int sellerId;
        decimal startPrice;
        DateTimeOffset startTime;
        DateTimeOffset endTime;
        DateTimeOffset? cancelledAt;
        decimal? highestBid;
        int? highestBidderId;

        await using (var command = new MySqlCommand("""
            SELECT a.seller_id, a.start_price, a.start_time, a.end_time, a.cancelled_at,
                (SELECT b.amount FROM bids b WHERE b.auction_id = a.id ORDER BY b.amount DESC, b.id LIMIT 1) AS highest_bid,
                (SELECT b.buyer_id FROM bids b WHERE b.auction_id = a.id ORDER BY b.amount DESC, b.id LIMIT 1) AS highest_bidder_id
            FROM auctions a WHERE a.id = @id;
            """, connection))
        {
            command.Parameters.AddWithValue("@id", auctionId);
            await using var reader = await command.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
                return (null, "Auction not found.", 404);

            sellerId = reader.GetInt32("seller_id");
            startPrice = reader.GetDecimal("start_price");
            startTime = ToUtc(reader.GetDateTime("start_time"));
            endTime = ToUtc(reader.GetDateTime("end_time"));
            cancelledAt = reader.IsDBNull(reader.GetOrdinal("cancelled_at")) ? null : ToUtc(reader.GetDateTime("cancelled_at"));
            highestBid = reader.IsDBNull(reader.GetOrdinal("highest_bid")) ? null : reader.GetDecimal("highest_bid");
            highestBidderId = reader.IsDBNull(reader.GetOrdinal("highest_bidder_id")) ? null : reader.GetInt32("highest_bidder_id");
        }

        var now = DateTimeOffset.UtcNow;
        AuctionStatus status = AuctionStatusRules.GetStatus(startTime, endTime, cancelledAt, now);

        string? error = BidRules.Validate(amount);
        if (error is not null)
            return (null, error, 400);

        error = BidRules.ValidateBidder(buyerId, sellerId);
        if (error is not null)
            return (null, error, 403);

        error = BidRules.ValidateStatus(status);
        if (error is not null)
            return (null, error, 409);

        error = BidRules.ValidateLeader(buyerId, highestBidderId);
        if (error is not null)
            return (null, error, 409);

        error = BidRules.ValidateAmount(amount, startPrice, highestBid);
        if (error is not null)
            return (null, error, 409);

        await using var insert = new MySqlCommand("""
            INSERT INTO bids (amount, time, buyer_id, auction_id)
            VALUES (@amount, @time, @buyer, @auction);
            """, connection);
        insert.Parameters.AddWithValue("@amount", amount);
        insert.Parameters.AddWithValue("@time", now.UtcDateTime);
        insert.Parameters.AddWithValue("@buyer", buyerId);
        insert.Parameters.AddWithValue("@auction", auctionId);
        await insert.ExecuteNonQueryAsync();
        var bid = new Bid(checked((int)insert.LastInsertedId), amount, now, buyerId, auctionId);
        return (bid, null, 201);
    }

    private static DateTimeOffset ToUtc(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
