using System.Globalization;
using SimpleAuctions.DTOs;
using SimpleAuctions.Models;
using SimpleAuctions.Repositories;
using SimpleAuctions.Rules;

namespace SimpleAuctions.Services;

// Lista, filtrera och sortera auktioner (F1–F8 i auktionsregler.md).
// Klockan skickas in, så att testerna kan bestämma vad klockan är.
public class AuctionListService(IAuctionReader reader, TimeProvider time)
{
    // Byggs från statusarna, så att meddelandet följer med om en status läggs till
    private static readonly string InvalidStatusMessage =
        $"Invalid status. Allowed values: {string.Join(", ", Enum.GetNames<AuctionStatus>())}, All.";

    private static readonly string[] SortValues = ["endTime", "startTime", "price", "bids"];
    private static readonly string[] OrderValues = ["asc", "desc"];

    // Ger antingen auktionerna eller ett felmeddelande (F7), som endpointen gör om till 400.
    // F1: utan filter visas bara pågående.
    public Task<(List<AuctionListItemDto> Auctions, string? Error)> GetAuctions(
        string? status, string? categoryId = null, string? sort = null, string? order = null) =>
        GetFiltered(status, categoryId, sort, order, sellerId: null, defaultStatus: AuctionStatus.Active);

    // Egna auktioner (E3–E7). E4: utan filter visas alla statusar (null). E5: samma kontroller som listan.
    public Task<(List<AuctionListItemDto> Auctions, string? Error)> GetSellerAuctions(
        int sellerId, string? status = null, string? categoryId = null, string? sort = null, string? order = null) =>
        GetFiltered(status, categoryId, sort, order, sellerId, defaultStatus: null);

    private async Task<(List<AuctionListItemDto> Auctions, string? Error)> GetFiltered(
        string? status, string? categoryId, string? sort, string? order, int? sellerId, AuctionStatus? defaultStatus)
    {
        // 1. Kontrollera värdena (F7). Inget ignoreras tyst, och skiftläget spelar ingen roll.

        // Utan filter gäller standardstatusen. F2: All betyder ingen statusfiltrering (null).
        AuctionStatus? wanted = defaultStatus;
        if (status is not null)
        {
            if (string.Equals(status, "All", StringComparison.OrdinalIgnoreCase))
                wanted = null;
            else
            {
                // Jämför med namnen, eftersom Enum.TryParse även godtar siffror som "1" och "99"
                string? name = FindIgnoreCase(Enum.GetNames<AuctionStatus>(), status);
                if (name is null)
                    return ([], InvalidStatusMessage);
                wanted = Enum.Parse<AuctionStatus>(name);
            }
        }

        // F4: utan sort sorteras listan på sluttid
        string sortBy = "endTime";
        if (sort is not null)
        {
            string? match = FindIgnoreCase(SortValues, sort);
            if (match is null)
                return ([], $"Invalid sort. Allowed values: {string.Join(", ", SortValues)}.");
            sortBy = match;
        }

        // F5: standardriktningen beror på vad som sorteras. startTime nyast först, bids flest först.
        bool descending = sortBy is "startTime" or "bids";
        if (order is not null)
        {
            string? match = FindIgnoreCase(OrderValues, order);
            if (match is null)
                return ([], $"Invalid order. Allowed values: {string.Join(", ", OrderValues)}.");
            descending = match == "desc";
        }

        // 2. Filtrera
        var auctions = await reader.GetAll();

        // E3: bara säljarens egna auktioner
        if (sellerId is not null)
            auctions = auctions.Where(a => a.SellerId == sellerId).ToList();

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

        // Statusen räknas ut enligt S1–S5 med den inskickade klockan
        DateTimeOffset now = time.GetUtcNow();
        if (wanted is not null)
        {
            auctions = auctions
                .Where(a => AuctionStatusRules.GetStatus(a.StartTime, a.EndTime, a.CancelledAt, now) == wanted)
                .ToList();
        }

        // 3. Gör om till listans format (F8), så att aktuellt pris och antal bud finns att sortera på
        var bids = (await reader.GetBidSummaries()).ToDictionary(b => b.AuctionId);
        var items = auctions.Select(a => AuctionListItemDto.From(a, bids.GetValueOrDefault(a.Id), now));

        // 4. Sortera (F4, F5)
        var sorted = sortBy switch
        {
            "startTime" => OrderBy(items, i => i.StartTime, descending),
            "price" => OrderBy(items, i => i.CurrentPrice, descending),
            "bids" => OrderBy(items, i => i.BidCount, descending),
            _ => OrderBy(items, i => i.EndTime, descending)
        };

        // F6: lika värden ordnas efter id, stigande, även när riktningen är fallande
        return (sorted.ThenBy(i => i.Id).ToList(), null);
    }

    private static IOrderedEnumerable<AuctionListItemDto> OrderBy<TKey>(
        IEnumerable<AuctionListItemDto> items, Func<AuctionListItemDto, TKey> key, bool descending) =>
        descending ? items.OrderByDescending(key) : items.OrderBy(key);

    private static string? FindIgnoreCase(string[] allowed, string value) =>
        allowed.FirstOrDefault(a => string.Equals(a, value, StringComparison.OrdinalIgnoreCase));
}
