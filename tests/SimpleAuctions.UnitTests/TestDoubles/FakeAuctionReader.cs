using SimpleAuctions.Models;
using SimpleAuctions.Repositories;

namespace SimpleAuctions.UnitTests.TestDoubles;

// Testdubbel (fake) för databasen: returnerar auktionerna testet själv har skapat.
// Då behövs ingen MySQL, och testet vet exakt vilka auktioner som finns.
public class FakeAuctionReader(List<Auction> auctions) : IAuctionReader
{
    public Task<List<Auction>> GetAll() => Task.FromResult(auctions);
}
