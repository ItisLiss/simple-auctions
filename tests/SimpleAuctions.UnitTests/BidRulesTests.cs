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
}