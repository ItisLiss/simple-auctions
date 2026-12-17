using SimpleAuctions.Models;
namespace SimpleAuctions.Rules;
public static class BidRules
{
    public const decimal MaximumAmount = 10_000_000m;

    public static string? Validate(decimal amount)
    {
        if (amount <= 0)
            return "Amount must be greater than 0.";

        if (amount > MaximumAmount)
            return "Amount must be at most 10 000 000 SEK.";

        if (decimal.Round(amount, 2) != amount)
            return "Amount must have at most two decimal places.";

        return null;
    }
    
    public static string? ValidateBidder(int buyerId, int sellerId)
    {
        if (buyerId == sellerId)
            return "The seller cannot bid on their own auction.";

        return null;
    }
    
    public static string? ValidateStatus(AuctionStatus status)
    {
        if (status != AuctionStatus.Active)
            return "Bids can only be placed on an active auction.";

        return null;
    }
    
    public static string? ValidateAmount(decimal amount, decimal startPrice, decimal? highestBid)
    {
        if (highestBid is null && amount < startPrice)
            return "The first bid must be at least the start price.";

                    if (highestBid is not null && amount < highestBid + 10)
            return "The bid must be at least 10 kr higher than the highest bid.";

        return null;
    }
    
    public static string? ValidateLeader(int buyerId, int? highestBidderId)
    {
        if (buyerId == highestBidderId)
            return "You already have the highest bid. You can't bid again until someone else has outbid you.";

        return null;
    }
}