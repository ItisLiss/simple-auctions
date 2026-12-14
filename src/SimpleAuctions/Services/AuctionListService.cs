using SimpleAuctions.Models;
using SimpleAuctions.Repositories;
using SimpleAuctions.Rules;

namespace SimpleAuctions.Services;

// Lista och filtrera auktioner (F1–F8 i auktionsregler.md).
// Klockan skickas in, så att testerna kan bestämma vad klockan är.
public class AuctionListService(IAuctionReader reader, TimeProvider time)
{
    // Ger antingen auktionerna eller ett felmeddelande (F7), som endpointen gör om till 400
    public async Task<(List<Auction> Auctions, string? Error)> GetAuctions(string? status)
    {
        var auctions = await reader.GetAll();

        // F2: All visar alla auktioner oavsett status
        if (string.Equals(status, "All", StringComparison.OrdinalIgnoreCase))
            return (auctions, null);

        // F1: utan filter visas bara pågående
        AuctionStatus wanted = AuctionStatus.Active;
        if (status is not null && !Enum.TryParse(status, ignoreCase: true, out wanted))
            return ([], null); // F7: tomt i det röda steget, så att testerna faller på sina assert

        // Statusen räknas ut enligt S1–S5 med den inskickade klockan
        DateTimeOffset now = time.GetUtcNow();
        var filtered = auctions
            .Where(a => AuctionStatusRules.GetStatus(a.StartTime, a.EndTime, a.CancelledAt, now) == wanted)
            .ToList();
        return (filtered, null);
    }
}
