using SimpleAuctions.Models;

namespace SimpleAuctions.Rules;

public static class WinnerRules
{
    public static int? GetWinnerId(AuctionStatus status, int? highestBidderId)
    {
        return highestBidderId;
    }
}