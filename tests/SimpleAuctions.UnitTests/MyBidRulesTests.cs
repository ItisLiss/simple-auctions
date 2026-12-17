using SimpleAuctions.Models;
using SimpleAuctions.Rules;

namespace SimpleAuctions.UnitTests;

// TDD: resultatet i "Mina bud" (U7). Användaren har id 2 i alla fall.
public class MyBidRulesTests
{
    [Theory]
    [InlineData(AuctionStatus.Active, 2, MyBidResult.Leading)]     // pågående, användaren leder
    [InlineData(AuctionStatus.Active, 3, MyBidResult.Outbid)]      // pågående, någon annan leder
    [InlineData(AuctionStatus.Ended, 2, MyBidResult.Won)]          // avslutad, användaren vann
    [InlineData(AuctionStatus.Ended, 3, MyBidResult.Lost)]         // avslutad, någon annan vann
    [InlineData(AuctionStatus.Cancelled, 2, MyBidResult.Lost)]     // avbruten: ingen vinnare, fast användaren hade högsta budet (V4)
    [InlineData(AuctionStatus.Cancelled, 3, MyBidResult.Lost)]     // avbruten, någon annan hade högsta budet
    public void U7_Result_depends_on_status_and_highest_bidder(AuctionStatus status, int highestBidderId, MyBidResult expected)
    {
        MyBidResult result = MyBidRules.GetResult(status, highestBidderId, userId: 2);

        Assert.Equal(expected, result);
    }
}