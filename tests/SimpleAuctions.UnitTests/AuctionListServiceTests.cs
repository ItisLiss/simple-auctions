using SimpleAuctions.DTOs;
using SimpleAuctions.Models;
using SimpleAuctions.Services;
using SimpleAuctions.UnitTests.TestDoubles;

namespace SimpleAuctions.UnitTests;

// Enhetstester för att lista, filtrera och sortera auktioner (F1–F3, F5–F8, F4 för endTime och startTime).
// Testdubblar i stället för databas och klocka, så att testerna styr båda.
public class AuctionListServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);

    private static Auction CreateAuction(int id, DateTimeOffset start, DateTimeOffset end, DateTimeOffset? cancelledAt = null, int categoryId = 1, int sellerId = 1) =>
        new(id, $"Auction {id}", "Description.", 100m, start, end, cancelledAt, SellerId: sellerId, CategoryId: categoryId);

    // En auktion med varje status, räknat från Now. Kategori 1, utom 3 och 6 som har kategori 5.
    private static readonly List<Auction> Auctions =
    [
        CreateAuction(1, Now.AddDays(1), Now.AddDays(8)),                         // Ej påbörjad
        CreateAuction(2, Now.AddDays(-1), Now.AddDays(7)),                        // Pågående
        CreateAuction(3, Now.AddDays(-8), Now.AddDays(-1), categoryId: 5),        // Avslutad
        CreateAuction(4, Now.AddDays(-2), Now.AddDays(5), Now.AddHours(-1)),      // Avbruten medan den pågick
        CreateAuction(5, Now.AddDays(-9), Now.AddDays(-2), Now.AddDays(-3)),      // Avbruten, sluttiden har passerat
        CreateAuction(6, Now.AddHours(-2), Now.AddDays(3), categoryId: 5)         // Pågående, för kategorifiltret
    ];

    private static AuctionListService CreateService() =>
        new(new FakeAuctionReader(Auctions), new FixedTimeProvider(Now));

    // Filtertesterna jämför id i stigande ordning, så att de inte beror på sorteringen
    private static async Task<int[]> GetIds(string? status, string? categoryId = null)
    {
        var (auctions, error) = await CreateService().GetAuctions(status, categoryId);
        Assert.Null(error); // Ett giltigt värde ska aldrig ge fel
        return auctions.Select(a => a.Id).Order().ToArray();
    }

    [Fact]
    public async Task F1_Without_filter_only_active_auctions_are_shown()
    {
        int[] ids = await GetIds(null);

        Assert.Equal(new[] { 2, 6 }, ids);
    }

    [Theory]
    [InlineData("NotStarted", new[] { 1 })]
    [InlineData("Active", new[] { 2, 6 })]
    [InlineData("Ended", new[] { 3 })]          // Inte 5: avbruten går före avslutad (S5)
    [InlineData("Cancelled", new[] { 4, 5 })]
    [InlineData("All", new[] { 1, 2, 3, 4, 5, 6 })]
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

    [Fact]
    public async Task F3_Category_filter_without_status_shows_active_auctions_in_category()
    {
        // F1 gäller fortfarande: bara pågående, så 6 men inte den avslutade 3
        int[] ids = await GetIds(null, "5");

        Assert.Equal(new[] { 6 }, ids);
    }

    [Fact]
    public async Task F3_Category_filter_can_be_combined_with_status()
    {
        int[] ids = await GetIds("All", "5");

        Assert.Equal(new[] { 3, 6 }, ids);
    }

    [Fact]
    public async Task F3_Known_category_without_auctions_gives_empty_list_without_error()
    {
        int[] ids = await GetIds("All", "2");

        Assert.Empty(ids);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("")]
    [InlineData("1.5")]
    [InlineData("0")]   // Gränsvärde under första kategorin
    [InlineData("6")]   // Gränsvärde över sista kategorin
    [InlineData("99")]
    public async Task F7_Invalid_category_is_rejected_with_allowed_values(string categoryId)
    {
        var (_, error) = await CreateService().GetAuctions(null, categoryId);

        Assert.Equal("Invalid categoryId. Allowed values: 1, 2, 3, 4, 5.", error);
    }

    // Sorteringstesterna jämför ordningen som tjänsten ger. status=All så att alla sex är med.
    // Sluttider:  5 (-2 d), 3 (-1 d), 6 (+3 d), 4 (+5 d), 2 (+7 d), 1 (+8 d)
    // Starttider: 5 (-9 d), 3 (-8 d), 4 (-2 d), 2 (-1 d), 6 (-2 h), 1 (+1 d)
    private static async Task<int[]> GetIdsInOrder(string? status, string? sort, string? order, List<Auction>? auctions = null, List<BidSummary>? bids = null)
    {
        var service = new AuctionListService(new FakeAuctionReader(auctions ?? Auctions, bidSummaries: bids), new FixedTimeProvider(Now));
        var (result, error) = await service.GetAuctions(status, null, sort, order);
        Assert.Null(error);
        return result.Select(a => a.Id).ToArray();
    }

    [Fact]
    public async Task F4_F5_Without_sort_the_list_is_sorted_on_end_time_ascending()
    {
        // Utan filter: de pågående 2 och 6, den som slutar först först
        int[] ids = await GetIdsInOrder(null, null, null);

        Assert.Equal(new[] { 6, 2 }, ids);
    }

    [Theory]
    [InlineData("endTime", null, new[] { 5, 3, 6, 4, 2, 1 })]     // Standard för endTime: stigande
    [InlineData("endTime", "desc", new[] { 1, 2, 4, 6, 3, 5 })]
    [InlineData("startTime", null, new[] { 1, 6, 2, 4, 3, 5 })]   // Standard för startTime: fallande, nyast först
    [InlineData("startTime", "asc", new[] { 5, 3, 4, 2, 6, 1 })]
    [InlineData("ENDTIME", "DESC", new[] { 1, 2, 4, 6, 3, 5 })]   // F7: skiftlägesokänsligt
    public async Task F4_F5_Sort_and_order(string sort, string? order, int[] expectedIds)
    {
        int[] ids = await GetIdsInOrder("All", sort, order);

        Assert.Equal(expectedIds, ids);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("desc")]
    public async Task F6_Same_end_time_is_ordered_by_id_ascending(string? order)
    {
        // Tre pågående auktioner med samma sluttid, i blandad ordning
        DateTimeOffset end = Now.AddDays(2);
        List<Auction> sameEnd =
        [
            CreateAuction(3, Now.AddDays(-1), end),
            CreateAuction(1, Now.AddDays(-1), end),
            CreateAuction(2, Now.AddDays(-1), end)
        ];

        int[] ids = await GetIdsInOrder(null, "endTime", order, sameEnd);

        Assert.Equal(new[] { 1, 2, 3 }, ids);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("")]
    [InlineData("name")]
    public async Task F7_Invalid_sort_is_rejected_with_allowed_values(string sort)
    {
        var (_, error) = await CreateService().GetAuctions(null, null, sort, null);

        Assert.Equal("Invalid sort. Allowed values: endTime, startTime, price, bids.", error);
    }

    [Theory]
    [InlineData("up")]
    [InlineData("")]
    [InlineData("ascending")]
    public async Task F7_Invalid_order_is_rejected_with_allowed_values(string order)
    {
        var (_, error) = await CreateService().GetAuctions(null, null, "endTime", order);

        Assert.Equal("Invalid order. Allowed values: asc, desc.", error);
    }

    // F8: status, aktuellt pris och antal bud. Auktion 2 (pågående, startpris 100) har två bud,
    // högst 150. Auktion 6 (pågående, startpris 100) har inga bud.
    private static readonly List<BidSummary> Bids = [new(2, 150m, 2)];

    private static async Task<AuctionListItemDto> GetItem(int id)
    {
        var service = new AuctionListService(new FakeAuctionReader(Auctions, bidSummaries: Bids), new FixedTimeProvider(Now));
        var (auctions, error) = await service.GetAuctions("All");
        Assert.Null(error);
        return auctions.Single(a => a.Id == id);
    }

    [Fact]
    public async Task F8_Auction_with_bids_shows_status_highest_bid_and_bid_count()
    {
        var item = await GetItem(2);

        Assert.Equal("Active", item.Status);
        Assert.Equal(150m, item.CurrentPrice);
        Assert.Equal(2, item.BidCount);
    }

    [Fact]
    public async Task F8_Auction_without_bids_shows_start_price_and_zero_bids()
    {
        // F4: aktuellt pris är startpriset när auktionen saknar bud
        var item = await GetItem(6);

        Assert.Equal("Active", item.Status);
        Assert.Equal(100m, item.CurrentPrice);
        Assert.Equal(0, item.BidCount);
    }

    [Theory]
    [InlineData(1, "NotStarted")]
    [InlineData(3, "Ended")]
    [InlineData(5, "Cancelled")]    // Avbruten går före avslutad (S5)
    public async Task F8_Status_is_shown_for_each_auction(int id, string expectedStatus)
    {
        var item = await GetItem(id);

        Assert.Equal(expectedStatus, item.Status);
    }

    // F4: sortering på aktuellt pris och antal bud. Alla sex har startpris 100.
    // Aktuellt pris: 1, 5, 6 = 100 (inga bud), 3 = 120, 2 = 150, 4 = 300
    // Antal bud:     1, 5, 6 = 0, 4 = 1, 2 = 2, 3 = 5
    private static readonly List<BidSummary> SortBids = [new(2, 150m, 2), new(3, 120m, 5), new(4, 300m, 1)];

    [Theory]
    [InlineData("price", null, new[] { 1, 5, 6, 3, 2, 4 })]    // Standard för price: billigast först. Lika pris efter id (F6)
    [InlineData("price", "desc", new[] { 4, 2, 3, 1, 5, 6 })]
    [InlineData("bids", null, new[] { 3, 2, 4, 1, 5, 6 })]     // Standard för bids: flest bud först
    [InlineData("bids", "asc", new[] { 1, 5, 6, 4, 2, 3 })]
    [InlineData("PRICE", "DESC", new[] { 4, 2, 3, 1, 5, 6 })]  // F7: skiftlägesokänsligt
    public async Task F4_F5_Sort_on_current_price_and_bid_count(string sort, string? order, int[] expectedIds)
    {
        int[] ids = await GetIdsInOrder("All", sort, order, bids: SortBids);

        Assert.Equal(expectedIds, ids);
    }

    // Egna auktioner (E3–E5, E7). Auktion 7 ägs av säljare 2, övriga av säljare 1.
    private static readonly List<Auction> SellerAuctions =
        [.. Auctions, CreateAuction(7, Now.AddDays(-1), Now.AddDays(2), sellerId: 2)];

    private static AuctionListService CreateSellerService() =>
        new(new FakeAuctionReader(SellerAuctions), new FixedTimeProvider(Now));

    [Fact]
    public async Task E3_E4_Seller_sees_own_auctions_in_all_statuses()
    {
        var (auctions, error) = await CreateSellerService().GetSellerAuctions(1);

        Assert.Null(error);
        Assert.Equal(new[] { 1, 2, 3, 4, 5, 6 }, auctions.Select(a => a.Id).Order().ToArray());
    }

    [Fact]
    public async Task E3_Seller_does_not_see_other_sellers_auctions()
    {
        var (auctions, _) = await CreateSellerService().GetSellerAuctions(2);

        Assert.Equal(new[] { 7 }, auctions.Select(a => a.Id).ToArray());
    }

    [Fact]
    public async Task E5_Status_filter_works_for_own_auctions()
    {
        var (auctions, error) = await CreateSellerService().GetSellerAuctions(1, "Active");

        Assert.Null(error);
        Assert.Equal(new[] { 2, 6 }, auctions.Select(a => a.Id).Order().ToArray());
    }

    [Fact]
    public async Task E5_Invalid_status_gives_same_error_as_list()
    {
        var (_, error) = await CreateSellerService().GetSellerAuctions(1, "Sold");

        Assert.Equal("Invalid status. Allowed values: NotStarted, Active, Ended, Cancelled, All.", error);
    }

    [Fact]
    public async Task E7_Seller_without_auctions_gets_empty_list()
    {
        var (auctions, error) = await CreateSellerService().GetSellerAuctions(3);

        Assert.Null(error);
        Assert.Empty(auctions);
    }
}
