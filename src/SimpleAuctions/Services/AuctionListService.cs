using System.Globalization;
using SimpleAuctions.Models;
using SimpleAuctions.Repositories;
using SimpleAuctions.Rules;

namespace SimpleAuctions.Services;

// Lista och filtrera auktioner (F1–F8 i auktionsregler.md).
// Klockan skickas in, så att testerna kan bestämma vad klockan är.
public class AuctionListService(IAuctionReader reader, TimeProvider time)
{
    // Byggs från statusarna, så att meddelandet följer med om en status läggs till
    private static readonly string InvalidStatusMessage =
        $"Invalid status. Allowed values: {string.Join(", ", Enum.GetNames<AuctionStatus>())}, All.";

    // Ger antingen auktionerna eller ett felmeddelande (F7), som endpointen gör om till 400
    public async Task<(List<Auction> Auctions, string? Error)> GetAuctions(string? status, string? categoryId = null, string? sort = null, string? order = null)
    {
        var auctions = await reader.GetAll();

        // F3: kategorin tas emot som text och kontrolleras mot kategorierna som finns (F7)
        if (categoryId is not null)
        {
            var categoryIds = await reader.GetCategoryIds();
            // NumberStyles.None: bara siffror, inte "+5", " 5" eller "1.5"
            if (!int.TryParse(categoryId, NumberStyles.None, CultureInfo.InvariantCulture, out int id)
                || !categoryIds.Contains(id))
                return ([], $"Invalid categoryId. Allowed values: {string.Join(", ", categoryIds)}.");
            auctions = auctions.Where(a => a.CategoryId == id).ToList();
        }

        // F2: All visar alla auktioner oavsett status
        if (string.Equals(status, "All", StringComparison.OrdinalIgnoreCase))
            return (auctions, null);

        // F1: utan filter visas bara pågående
        AuctionStatus wanted = AuctionStatus.Active;
        if (status is not null)
        {
            // F7: jämför med namnen, eftersom Enum.TryParse även godtar siffror som "1" och "99"
            string? name = Enum.GetNames<AuctionStatus>()
                .FirstOrDefault(n => string.Equals(n, status, StringComparison.OrdinalIgnoreCase));
            if (name is null)
                return ([], InvalidStatusMessage);
            wanted = Enum.Parse<AuctionStatus>(name);
        }

        // Statusen räknas ut enligt S1–S5 med den inskickade klockan
        DateTimeOffset now = time.GetUtcNow();
        var filtered = auctions
            .Where(a => AuctionStatusRules.GetStatus(a.StartTime, a.EndTime, a.CancelledAt, now) == wanted)
            .ToList();
        return (filtered, null);
    }
}
