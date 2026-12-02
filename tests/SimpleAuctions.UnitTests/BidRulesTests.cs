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
}