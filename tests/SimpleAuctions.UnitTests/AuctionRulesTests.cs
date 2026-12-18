using SimpleAuctions.Rules;

namespace SimpleAuctions.UnitTests;

// Enhetstester för reglerna när en auktion skapas (A2, A3, A4, A5).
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

    // A1: saknat, tomt eller bara blanksteg avvisas
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void A1_Missing_or_empty_name_is_rejected(string? name)
    {
        string? error = AuctionRules.ValidateName(name);

        Assert.Equal("Name is required.", error);
    }

    // A1: längden räknas efter att blanksteg runt tagits bort
    [Theory]
    [InlineData(1, 0, null)]                                       // ett tecken
    [InlineData(200, 0, null)]                                     // exakt 200
    [InlineData(200, 2, null)]                                     // 200 plus två blanksteg på varje sida
    [InlineData(201, 0, "Name must be at most 200 characters.")]  // ett för mycket
    public void A1_Name_length_is_counted_after_trimming(int length, int spaces, string? expected)
    {
        string pad = new(' ', spaces);
        string name = pad + new string('a', length) + pad;

        string? error = AuctionRules.ValidateName(name);

        Assert.Equal(expected, error);
    }

    // A4 och A5: starttid och sluttid. Fast klocka, så att gränsvärdena går att träffa exakt.

    private static readonly DateTimeOffset Now = new(2026, 12, 15, 12, 0, 0, TimeSpan.Zero);
    private const string DurationError = "The auction must last at least 1 hour and at most 30 days.";
    private const string PastStartError = "Start time cannot be in the past.";
    private const string EndBeforeStartError = "End time must be after start time.";

    [Theory]
    [InlineData(3600)]          // Exakt 1 timme
    [InlineData(30 * 86400)]    // Exakt 30 dagar
    public void A5_Duration_at_the_limits_is_accepted(int seconds)
    {
        // Utan starttid startar auktionen nu (A4)
        string? error = AuctionRules.ValidateTimes(null, Now.AddSeconds(seconds), Now);

        Assert.Null(error);
    }

    [Theory]
    [InlineData(3600 - 1)]          // 1 sekund under 1 timme
    [InlineData(5 * 60)]            // 5 minuter, som L74
    [InlineData(30 * 86400 + 1)]    // 1 sekund över 30 dagar
    [InlineData(60 * 86400)]        // 60 dagar, som L75
    public void A5_Duration_outside_the_limits_is_rejected(int seconds)
    {
        string? error = AuctionRules.ValidateTimes(null, Now.AddSeconds(seconds), Now);

        Assert.Equal(DurationError, error);
    }

    [Fact]
    public void A5_Duration_is_counted_from_the_start_time_not_from_now()
    {
        // Startar om 10 dagar och pågår exakt 30 dagar: 40 dagar från nu, men godkänd
        DateTimeOffset start = Now.AddDays(10);

        string? error = AuctionRules.ValidateTimes(start, start.AddDays(30), Now);

        Assert.Null(error);
    }

    [Fact]
    public void A5_Future_start_with_too_long_duration_is_rejected()
    {
        DateTimeOffset start = Now.AddDays(10);

        string? error = AuctionRules.ValidateTimes(start, start.AddDays(30).AddSeconds(1), Now);

        Assert.Equal(DurationError, error);
    }

    [Theory]
    [InlineData(0)]     // Exakt nu
    [InlineData(-60)]   // 1 minut bakåt, inom marginalen
    public void A4_Start_time_now_or_within_tolerance_is_accepted(int seconds)
    {
        DateTimeOffset start = Now.AddSeconds(seconds);

        string? error = AuctionRules.ValidateTimes(start, start.AddDays(1), Now);

        Assert.Null(error);
    }

    [Theory]
    [InlineData(-61)]       // 1 sekund utanför marginalen
    [InlineData(-86400)]    // Igår, som L76
    public void A4_Start_time_in_the_past_is_rejected(int seconds)
    {
        DateTimeOffset start = Now.AddSeconds(seconds);

        string? error = AuctionRules.ValidateTimes(start, start.AddDays(1), Now);

        Assert.Equal(PastStartError, error);
    }

    [Theory]
    [InlineData(0)]         // Slutar samtidigt som den startar
    [InlineData(-86400)]    // Slutar en dag före starten, som L77
    public void A5_End_time_not_after_start_time_is_rejected(int secondsAfterStart)
    {
        DateTimeOffset start = Now.AddDays(2);

        string? error = AuctionRules.ValidateTimes(start, start.AddSeconds(secondsAfterStart), Now);

        // Eget meddelande, eftersom "för kort" vore missvisande när sluttiden ligger före starten
        Assert.Equal(EndBeforeStartError, error);
    }
}
