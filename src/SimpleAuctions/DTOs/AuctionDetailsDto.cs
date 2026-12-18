using SimpleAuctions.Models;
using SimpleAuctions.Rules;

namespace SimpleAuctions.DTOs;

// Svaret för GET /api/auctions/{id}: auktionens fält, status (S1–S5),
// aktuellt pris (V5), vinnare och slutpris (V1–V4) samt budhistoriken.
public record AuctionDetailsDto(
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
    int? WinnerId,
    decimal? FinalPrice,
    List<Bid> Bids)
{
    // bids ska vara sorterade med högsta budet först (som BidRepository.GetByAuction).
    public static AuctionDetailsDto From(Auction auction, List<Bid> bids, DateTimeOffset now)
    {
        var status = AuctionStatusRules.GetStatus(auction.StartTime, auction.EndTime, auction.CancelledAt, now);
        var highest = bids.FirstOrDefault();

        return new AuctionDetailsDto(
            auction.Id, auction.Name, auction.Description, auction.StartPrice,
            auction.StartTime, auction.EndTime, auction.CancelledAt,
            auction.SellerId, auction.CategoryId,
            Status: status.ToString(),
            // Darias gemensamma regel: högsta budet, eller startpriset utan bud (V5, F4)
            CurrentPrice: WinnerRules.GetCurrentPrice(auction.StartPrice, highest?.Amount),
            WinnerId: WinnerRules.GetWinnerId(status, highest?.BuyerId),
            FinalPrice: WinnerRules.GetFinalPrice(status, highest?.Amount),
            Bids: bids);
    }
}
