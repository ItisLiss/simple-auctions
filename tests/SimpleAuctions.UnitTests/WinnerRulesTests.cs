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
}