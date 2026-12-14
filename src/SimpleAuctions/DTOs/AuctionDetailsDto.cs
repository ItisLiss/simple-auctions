using SimpleAuctions.Models;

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
    decimal? CurrentPrice,
    int? WinnerId,
    decimal? FinalPrice,
    List<Bid> Bids)
{
    // bids ska vara sorterade med högsta budet först (som BidRepository.GetByAuction).
    public static AuctionDetailsDto From(Auction auction, List<Bid> bids, DateTimeOffset now)
    {
        // Status, pris och vinnare räknas inte ut än (TDD, röd).
        return new AuctionDetailsDto(
            auction.Id, auction.Name, auction.Description, auction.StartPrice,
            auction.StartTime, auction.EndTime, auction.CancelledAt,
            auction.SellerId, auction.CategoryId,
            Status: "", CurrentPrice: null, WinnerId: null, FinalPrice: null, Bids: bids);
    }
}
