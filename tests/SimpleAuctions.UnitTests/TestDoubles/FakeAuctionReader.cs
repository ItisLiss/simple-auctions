using SimpleAuctions.Models;
using SimpleAuctions.Repositories;

namespace SimpleAuctions.UnitTests.TestDoubles;

// Testdubbel (fake) för databasen: returnerar auktionerna testet själv har skapat.
// Då behövs ingen MySQL, och testet vet exakt vilka auktioner som finns.
// Kategorierna är 1–5 som i seed och inga auktioner har bud, om testet inte anger annat.
public class FakeAuctionReader(List<Auction> auctions, List<int>? categoryIds = null, List<BidSummary>? bidSummaries = null) : IAuctionReader
{
    public Task<List<Auction>> GetAll() => Task.FromResult(auctions);

    public Task<List<int>> GetCategoryIds() => Task.FromResult(categoryIds ?? [1, 2, 3, 4, 5]);

    public Task<List<BidSummary>> GetBidSummaries() => Task.FromResult(bidSummaries ?? []);
}
