using SimpleAuctions.Models;

namespace SimpleAuctions.Rules;

public static class WinnerRules
{
    public static int? GetWinnerId(AuctionStatus status, int? highestBidderId)
    {
        
         if (status != AuctionStatus.Ended)
            return null;
            
        return highestBidderId;

      
    }
}