namespace SimpleAuctions.Models;

// Högsta bud och antal bud för en auktion, för listan (F4, F8).
// Auktioner utan bud har ingen BidSummary.
public record BidSummary(int AuctionId, decimal HighestBid, int BidCount);
