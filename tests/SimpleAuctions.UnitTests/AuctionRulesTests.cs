using SimpleAuctions.Rules;

namespace SimpleAuctions.UnitTests;

// Enhetstester för reglerna när en auktion skapas (A3: startpris minst 25 kr).
public class AuctionRulesTests
{
    [Fact]
    public void A3_Start_price_below_minimum_is_rejected()
    {
        // Arrange: ett öre under gränsen
        decimal startPrice = 24.99m;

        // Act
        string? error = AuctionRules.ValidateStartPrice(startPrice);

        // Assert: ett felmeddelande ska komma tillbaka
        Assert.NotNull(error);
    }

    [Fact]
    public void A3_Start_price_at_minimum_is_accepted()
    {
        decimal startPrice = 25.00m;

        string? error = AuctionRules.ValidateStartPrice(startPrice);

        Assert.Null(error);
    }

    [Fact]
    public void A3_Start_price_just_above_minimum_is_accepted()
    {
        decimal startPrice = 25.01m;

        string? error = AuctionRules.ValidateStartPrice(startPrice);

        Assert.Null(error);
    }

    [Fact]
    public void A3_Start_price_at_maximum_is_accepted()
    {
        decimal startPrice = 10_000_000.00m;

        string? error = AuctionRules.ValidateStartPrice(startPrice);

        Assert.Null(error);
    }

    [Fact]
    public void A3_Start_price_above_maximum_is_rejected()
    {
        // Ett öre över gränsen
        decimal startPrice = 10_000_000.01m;

        string? error = AuctionRules.ValidateStartPrice(startPrice);

        Assert.NotNull(error);
    }

    [Fact]
    public void A3_Start_price_with_two_decimals_is_accepted()
    {
        decimal startPrice = 99.99m;

        string? error = AuctionRules.ValidateStartPrice(startPrice);

        Assert.Null(error);
    }

    [Fact]
    public void A3_Start_price_with_three_decimals_is_rejected()
    {
        // En decimal för mycket, inom det tillåtna beloppsintervallet
        decimal startPrice = 25.001m;

        string? error = AuctionRules.ValidateStartPrice(startPrice);

        Assert.NotNull(error);
    }
}
