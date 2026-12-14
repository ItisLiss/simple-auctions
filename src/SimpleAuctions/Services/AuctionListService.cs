using SimpleAuctions.Models;
using SimpleAuctions.Repositories;
using SimpleAuctions.Rules;

namespace SimpleAuctions.Services;

// Lista och filtrera auktioner (F1–F8 i auktionsregler.md).
// Klockan skickas in, så att testerna kan bestämma vad klockan är.
public class AuctionListService(IAuctionReader reader, TimeProvider time)
{
    public async Task<List<Auction>> GetAuctions(string? status)
    {
        var auctions = await reader.GetAll();

        // F2: All visar alla auktioner oavsett status
        if (string.Equals(status, "All", StringComparison.OrdinalIgnoreCase))
            return auctions;

        // F1: utan filter visas bara pågående
        AuctionStatus wanted = AuctionStatus.Active;
        if (status is not null && !Enum.TryParse(status, ignoreCase: true, out wanted))
            return []; // F7: ogiltigt värde ska ge 400, det byggs i nästa steg

        // Statusen räknas ut enligt S1–S5 med den inskickade klockan
        DateTimeOffset now = time.GetUtcNow();
        return auctions
            .Where(a => AuctionStatusRules.GetStatus(a.StartTime, a.EndTime, a.CancelledAt, now) == wanted)
            .ToList();
    }
}
