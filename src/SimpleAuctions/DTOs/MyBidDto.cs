using SimpleAuctions.Models;
using SimpleAuctions.Rules;

namespace SimpleAuctions.DTOs;

// En rad i "Mina bud" (U7): auktionen, användarens högsta bud, status och resultat.
public record MyBidDto(
    int AuctionId,
    string AuctionName,
    decimal MyHighestBid,
    DateTimeOffset MyLatestBidTime,
    string Status,
    string Result)
{
    public static MyBidDto From(MyBid bid, int userId, DateTimeOffset now)
    {
        var status = AuctionStatusRules.GetStatus(bid.StartTime, bid.EndTime, bid.CancelledAt, now);

        return new MyBidDto(
            bid.AuctionId, bid.AuctionName, bid.MyHighestBid, bid.MyLatestBidTime,
            Status: status.ToString(),
            Result: MyBidRules.GetResult(status, bid.HighestBidderId, userId).ToString());
    }
}
