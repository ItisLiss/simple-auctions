namespace SimpleAuctions.Models;

// Status lagras inte, den räknas ut från tiderna och CancelledAt (AuctionStatusRules).
public record Auction(
    int Id,
    string Name,
    string Description,
    decimal StartPrice,
    DateTimeOffset StartTime,
    DateTimeOffset EndTime,
    DateTimeOffset? CancelledAt,
    int SellerId,
    int CategoryId);
