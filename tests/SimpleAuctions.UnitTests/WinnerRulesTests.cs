using SimpleAuctions.Models;
using SimpleAuctions.Rules;

namespace SimpleAuctions.UnitTests;

public class WinnerRulesTests
{
    [Fact]
    public void V1_Ended_auction_winner_is_highest_bidder()
    {
        AuctionStatus status = AuctionStatus.Ended;
        int highestBidderId = 2;

        int? winnerId = WinnerRules.GetWinnerId(status, highestBidderId);

        Assert.Equal(2, winnerId);
    }
        [Fact]
    public void V4_Cancelled_auction_has_no_winner()
    {
        AuctionStatus status = AuctionStatus.Cancelled;
        int highestBidderId = 2;

        int? winnerId = WinnerRules.GetWinnerId(status, highestBidderId);

        Assert.Null(winnerId);
    }
        [Fact]
    public void V2_Final_price_is_winning_bid()
    {
        AuctionStatus status = AuctionStatus.Ended;
        decimal highestBid = 70.00m;

        decimal? finalPrice = WinnerRules.GetFinalPrice(status, highestBid);

        Assert.Equal(70.00m, finalPrice);
    }
}