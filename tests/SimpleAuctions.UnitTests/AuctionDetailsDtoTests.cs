using SimpleAuctions.DTOs;
using SimpleAuctions.Models;

namespace SimpleAuctions.UnitTests;

// Enhetstester för hur en auktion visas: status (S1–S5), aktuellt pris (V5),
// vinnare och slutpris (V1–V4). Fasta tider, så att testerna inte beror på klockan.
public class AuctionDetailsDtoTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset End = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);

    private static Auction CreateAuction(DateTimeOffset? cancelledAt = null) =>
        new(1, "Jacket", "Black winter jacket.", 100m, Start, End, cancelledAt, SellerId: 1, CategoryId: 1);

    // Högsta budet först, som BidRepository.GetByAuction sorterar
    private static readonly List<Bid> Bids =
    [
        new(3, 120m, Start.AddHours(3), BuyerId: 2, AuctionId: 1),
        new(2, 110m, Start.AddHours(2), BuyerId: 3, AuctionId: 1),
        new(1, 100m, Start.AddHours(1), BuyerId: 2, AuctionId: 1)
    ];

    [Fact]
    public void S1_Before_start_shows_not_started()
    {
        var details = AuctionDetailsDto.From(CreateAuction(), [], Start.AddSeconds(-1));

        Assert.Equal("NotStarted", details.Status);
    }

    [Fact]
    public void S2_V5_Active_auction_shows_current_price_but_no_winner()
    {
        var details = AuctionDetailsDto.From(CreateAuction(), Bids, Start.AddDays(1));

        Assert.Equal("Active", details.Status);
        Assert.Equal(120m, details.CurrentPrice);
        Assert.Null(details.WinnerId);
        Assert.Null(details.FinalPrice);
    }

    [Fact]
    public void S3_V1_V2_Ended_auction_shows_highest_bidder_as_winner_and_final_price()
    {
        var details = AuctionDetailsDto.From(CreateAuction(), Bids, End);

        Assert.Equal("Ended", details.Status);
        Assert.Equal(2, details.WinnerId);
        Assert.Equal(120m, details.FinalPrice);
    }

    [Fact]
    public void V3_Ended_auction_without_bids_has_no_winner_and_no_final_price()
    {
        var details = AuctionDetailsDto.From(CreateAuction(), [], End);

        Assert.Equal("Ended", details.Status);
        // Utan bud är aktuellt pris startpriset, som i listan (F4, Darias GetCurrentPrice)
        Assert.Equal(100m, details.CurrentPrice);
        Assert.Null(details.WinnerId);
        Assert.Null(details.FinalPrice);
    }

    [Fact]
    public void S5_V4_Cancelled_auction_with_bids_has_no_winner_but_keeps_bids()
    {
        var details = AuctionDetailsDto.From(CreateAuction(cancelledAt: Start.AddDays(2)), Bids, End.AddDays(1));

        Assert.Equal("Cancelled", details.Status);
        Assert.Null(details.WinnerId);
        Assert.Null(details.FinalPrice);
        Assert.Equal(3, details.Bids.Count);
    }
}
