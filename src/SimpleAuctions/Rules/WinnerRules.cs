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
    
    public static decimal? GetFinalPrice(AuctionStatus status, decimal? highestBid)
    {
        if (status != AuctionStatus.Ended)
            return null;

        return highestBid;
    }
    
    public static decimal GetCurrentPrice(decimal startPrice, decimal? highestBid)
    {
        if (highestBid is null)
            return startPrice;

        return highestBid.Value;
    }
}