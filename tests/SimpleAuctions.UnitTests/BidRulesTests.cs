using SimpleAuctions.Models;
using SimpleAuctions.Rules;

namespace SimpleAuctions.UnitTests;

public class BidRulesTests
{
    [Fact]
    public void B4_Amount_zero_returns_error()
    {
        // Arrange
        decimal amount = 0;

        // Act
        string? result = BidRules.Validate(amount);

        // Assert
        Assert.NotNull(result);
    }
        [Fact]
    public void B3_Seller_cannot_bid_on_own_auction()
    {
        int sellerId = 1;
        int buyerId = 1;

        string? result = BidRules.ValidateBidder(buyerId, sellerId);

        Assert.NotNull(result);
    }
        [Fact]
    public void B2_Bid_on_ended_auction_returns_error()
    {
        AuctionStatus status = AuctionStatus.Ended;

        string? result = BidRules.ValidateStatus(status);

        Assert.NotNull(result);
    }
        [Fact]
    public void B5_First_bid_below_start_price_returns_error()
    {
        decimal startPrice = 25.00m;
        decimal amount = 24.99m;

        string? result = BidRules.ValidateAmount(amount, startPrice, null);

        Assert.NotNull(result);
    }
        [Fact]
    public void B6_Bid_below_highest_bid_plus_10_returns_error()
    {
        decimal startPrice = 25.00m;
        decimal highestBid = 55.00m;
        decimal amount = 64.99m;

        string? result = BidRules.ValidateAmount(amount, startPrice, highestBid);

        Assert.NotNull(result);
    }
        [Fact]
    public void B8_Leader_cannot_raise_own_bid()
    {
        int buyerId = 2;
        int highestBidderId = 2;

        string? result = BidRules.ValidateLeader(buyerId, highestBidderId);

        Assert.NotNull(result);
    }
    
    [Fact]
    public void B4_Amount_above_maximum_is_rejected()
    {
        string? error = BidRules.Validate(10_000_000.01m);

         Assert.Equal("Amount must be at most 10 000 000 SEK.", error);
    }

    [Fact]
    public void B4_Amount_at_maximum_is_accepted()
    {
        string? error = BidRules.Validate(10_000_000.00m);

        Assert.Null(error);
    }
}