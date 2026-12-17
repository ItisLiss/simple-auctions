using SimpleAuctions.Models;
using SimpleAuctions.Rules;

namespace SimpleAuctions.DTOs;

// En auktion i listan för GET /api/auctions (F8): samma fält som när en auktion
// skapas, plus status, aktuellt pris och antal bud.
public record AuctionListItemDto(
    int Id,
    string Name,
    string Description,
    decimal StartPrice,
    DateTimeOffset StartTime,
    DateTimeOffset EndTime,
    DateTimeOffset? CancelledAt,
    int SellerId,
    int CategoryId,
    string Status,
    decimal CurrentPrice,
    int BidCount)
{
    // bids är null om auktionen saknar bud
    public static AuctionListItemDto From(Auction auction, BidSummary? bids, DateTimeOffset now)
    {
        var status = AuctionStatusRules.GetStatus(auction.StartTime, auction.EndTime, auction.CancelledAt, now);

        return new AuctionListItemDto(
            auction.Id, auction.Name, auction.Description, auction.StartPrice,
            auction.StartTime, auction.EndTime, auction.CancelledAt,
            auction.SellerId, auction.CategoryId,
            Status: status.ToString(),
            // Darias gemensamma regel: högsta budet, eller startpriset utan bud (V5, F4)
            CurrentPrice: WinnerRules.GetCurrentPrice(auction.StartPrice, bids?.HighestBid),
            BidCount: bids?.BidCount ?? 0);
    }
}
