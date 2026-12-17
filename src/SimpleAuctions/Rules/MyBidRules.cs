using SimpleAuctions.Models;

namespace SimpleAuctions.Rules;

public static class MyBidRules
{
    // U7: leder, utbjuden, vann eller vann inte.
    public static MyBidResult GetResult(AuctionStatus status, int? highestBidderId, int userId)
    {
        bool isHighest = highestBidderId == userId;

        if (status == AuctionStatus.Active)
            return isHighest ? MyBidResult.Leading : MyBidResult.Outbid;

        // Avslutad: vinnaren avgörs av WinnerRules. En avbruten auktion har ingen vinnare (V4).
        return WinnerRules.GetWinnerId(status, highestBidderId) == userId ? MyBidResult.Won : MyBidResult.Lost;
    }
}