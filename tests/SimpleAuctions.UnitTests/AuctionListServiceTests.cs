using SimpleAuctions.Models;
using SimpleAuctions.Services;
using SimpleAuctions.UnitTests.TestDoubles;

namespace SimpleAuctions.UnitTests;

// Enhetstester för att lista och filtrera auktioner (F1, F2, F7).
// Testdubblar i stället för databas och klocka, så att testerna styr båda.
public class AuctionListServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);

    private static Auction CreateAuction(int id, DateTimeOffset start, DateTimeOffset end, DateTimeOffset? cancelledAt = null) =>
        new(id, $"Auction {id}", "Description.", 100m, start, end, cancelledAt, SellerId: 1, CategoryId: 1);

    // En auktion med varje status, räknat från Now
    private static readonly List<Auction> Auctions =
    [
        CreateAuction(1, Now.AddDays(1), Now.AddDays(8)),                         // Ej påbörjad
        CreateAuction(2, Now.AddDays(-1), Now.AddDays(7)),                        // Pågående
        CreateAuction(3, Now.AddDays(-8), Now.AddDays(-1)),                       // Avslutad
        CreateAuction(4, Now.AddDays(-2), Now.AddDays(5), Now.AddHours(-1)),      // Avbruten medan den pågick
        CreateAuction(5, Now.AddDays(-9), Now.AddDays(-2), Now.AddDays(-3))       // Avbruten, sluttiden har passerat
    ];

    private static AuctionListService CreateService() =>
        new(new FakeAuctionReader(Auctions), new FixedTimeProvider(Now));

    // Sorteringen (F4–F6) är inte byggd än, så testerna jämför id i stigande ordning
    private static async Task<int[]> GetIds(string? status)
    {
        var (auctions, error) = await CreateService().GetAuctions(status);
        Assert.Null(error); // Ett giltigt värde ska aldrig ge fel
        return auctions.Select(a => a.Id).Order().ToArray();
    }

    [Fact]
    public async Task F1_Without_filter_only_active_auctions_are_shown()
    {
        int[] ids = await GetIds(null);

        Assert.Equal(new[] { 2 }, ids);
    }

    [Theory]
    [InlineData("NotStarted", new[] { 1 })]
    [InlineData("Active", new[] { 2 })]
    [InlineData("Ended", new[] { 3 })]          // Inte 5: avbruten går före avslutad (S5)
    [InlineData("Cancelled", new[] { 4, 5 })]
    [InlineData("All", new[] { 1, 2, 3, 4, 5 })]
    public async Task F2_Status_filter_shows_only_that_status(string status, int[] expectedIds)
    {
        int[] ids = await GetIds(status);

        Assert.Equal(expectedIds, ids);
    }

    [Theory]
    [InlineData("ended")]
    [InlineData("ENDED")]
    public async Task F7_Status_filter_is_case_insensitive(string status)
    {
        int[] ids = await GetIds(status);

        Assert.Equal(new[] { 3 }, ids);
    }

    [Theory]
    [InlineData("Sold")]
    [InlineData("abc")]
    [InlineData("")]
    [InlineData("1")]   // Enum.TryParse godtar siffror, "1" skulle annars tyst bli Active
    [InlineData("99")]  // och "99" ett statusvärde som inte finns
    public async Task F7_Invalid_status_is_rejected_with_allowed_values(string status)
    {
        var (_, error) = await CreateService().GetAuctions(status);

        Assert.Equal("Invalid status. Allowed values: NotStarted, Active, Ended, Cancelled, All.", error);
    }
}
