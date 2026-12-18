namespace SimpleAuctions.Models;

// En auktion som användaren har budat på (U7). En rad per auktion.
public record MyBid(
    int AuctionId,
    string AuctionName,
    DateTimeOffset StartTime,
    DateTimeOffset EndTime,
    DateTimeOffset? CancelledAt,
    decimal MyHighestBid,
    DateTimeOffset MyLatestBidTime,
    int HighestBidderId);
    