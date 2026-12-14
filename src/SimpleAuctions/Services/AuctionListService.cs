using SimpleAuctions.Models;
using SimpleAuctions.Repositories;

namespace SimpleAuctions.Services;

// Lista och filtrera auktioner (F1–F8 i auktionsregler.md).
// Klockan skickas in, så att testerna kan bestämma vad klockan är.
public class AuctionListService(IAuctionReader reader, TimeProvider time)
{
    public Task<List<Auction>> GetAuctions(string? status)
    {
        // Tom i det röda steget, så att testerna bygger och faller på sina assert
        return Task.FromResult(new List<Auction>());
    }
}
