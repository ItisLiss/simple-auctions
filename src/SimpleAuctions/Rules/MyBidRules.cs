using SimpleAuctions.Models;

namespace SimpleAuctions.Rules;

public static class MyBidRules
{
    // U7: leder, utbjuden, vann eller vann inte.
    public static MyBidResult GetResult(AuctionStatus status, int? highestBidderId, int userId)
    {
        throw new NotImplementedException();
    }
}