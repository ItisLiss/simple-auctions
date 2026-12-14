using SimpleAuctions.Models;

namespace SimpleAuctions.Repositories;

// Det listan behöver kunna läsa. AuctionRepository läser från databasen,
// och i enhetstesterna används FakeAuctionReader med en lista i minnet.
public interface IAuctionReader
{
    Task<List<Auction>> GetAll();

    // Kategorierna som finns, för att kontrollera categoryId och ange tillåtna värden (F3, F7)
    Task<List<int>> GetCategoryIds();
}
