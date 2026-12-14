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

    // A2: beskrivningen är obligatorisk, högst 2000 tecken

    [Fact]
    public void A2_Missing_description_is_rejected()
    {
        // Utelämnad description i JSON blir null (L49)
        string? error = AuctionRules.ValidateDescription(null);

        Assert.NotNull(error);
    }

    [Fact]
    public void A2_Description_with_only_spaces_is_rejected()
    {
        string? error = AuctionRules.ValidateDescription("   ");

        Assert.NotNull(error);
    }

    [Fact]
    public void A2_Description_at_maximum_length_is_accepted()
    {
        string description = new('a', 2000);

        string? error = AuctionRules.ValidateDescription(description);

        Assert.Null(error);
    }

    [Fact]
    public void A2_Description_above_maximum_length_is_rejected()
    {
        // Ett tecken över gränsen
        string description = new('a', 2001);

        string? error = AuctionRules.ValidateDescription(description);

        // Exakt text, så att refaktorering av meddelandet inte ändrar det
        Assert.Equal("Description must be at most 2000 characters.", error);
    }
}
