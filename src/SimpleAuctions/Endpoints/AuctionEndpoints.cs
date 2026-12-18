using SimpleAuctions.DTOs;
using SimpleAuctions.Repositories;
using SimpleAuctions.Rules;
using SimpleAuctions.Services;

namespace SimpleAuctions.Endpoints;

public static class AuctionEndpoints
{
    public static void MapAuctionEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/auctions");
        // F1–F7: filter och sortering tas emot som text, så att ogiltiga värden ger vårt eget 400
        group.MapGet("", async (string? status, string? categoryId, string? sort, string? order, AuctionListService list) =>
        {
            var (auctions, error) = await list.GetAuctions(status, categoryId, sort, order);
            if (error is not null) return Results.BadRequest(new { message = error });
            return Results.Ok(auctions);
        });
        // Egna auktioner (E1–E7). Säljaren tas från sessionen (E3, A7), aldrig från adressen.
        // Ligger här och inte i UserEndpoints, eftersom den använder AuctionListService.
        app.MapGet("/api/users/me/auctions", async (string? status, string? categoryId, string? sort, string? order,
            HttpContext context, AuctionListService list) =>
        {
            int? sellerId = context.Session.GetInt32("UserId");
            if (sellerId is null) return Results.Unauthorized();   // E2
            var (auctions, error) = await list.GetSellerAuctions(sellerId.Value, status, categoryId, sort, order);
            if (error is not null) return Results.BadRequest(new { message = error });   // E5, F7
            return Results.Ok(auctions);   // E7: tom lista ger 200 med []
        });
        group.MapGet("/{id:int}", async (int id, AuctionRepository auctions, BidRepository bids) =>
        {
            var auction = await auctions.GetById(id);
            if (auction is null) return Results.NotFound();
            var history = await bids.GetByAuction(id);
            // Status, aktuellt pris, vinnare och slutpris räknas ut i AuctionDetailsDto (S1–S5, V1–V5)
            return Results.Ok(AuctionDetailsDto.From(auction, history, DateTimeOffset.UtcNow));
        });
        group.MapPost("", async (CreateAuctionDto data, HttpContext context, AuctionRepository repository, TimeProvider time) =>
        {
            int? sellerId = context.Session.GetInt32("UserId");
            if (sellerId is null) return Results.Unauthorized();
            // Samma tidpunkt för alla kontroller och för starttiden nedan
            DateTimeOffset now = time.GetUtcNow();
            // A1: namnet är obligatoriskt och högst 200 tecken efter trimning.
            // Sluttiden kontrolleras av ValidateTimes nedan (A5).
            var nameError = AuctionRules.ValidateName(data.Name);
            if (nameError is not null)
                return Results.BadRequest(new { message = nameError });
            // A3: startpris minst 25 kr, högst 10 000 000 kr och högst två decimaler
            var startPriceError = AuctionRules.ValidateStartPrice(data.StartPrice);
            if (startPriceError is not null)
                return Results.BadRequest(new { message = startPriceError });

            // A2: beskrivningen är obligatorisk och högst 2000 tecken
            var descriptionError = AuctionRules.ValidateDescription(data.Description);
            if (descriptionError is not null)
                return Results.BadRequest(new { message = descriptionError });

            // A4 och A5: starttid inte i det förflutna, sluttid efter starten, 1 timme till 30 dagar
            var timesError = AuctionRules.ValidateTimes(data.StartTime, data.EndTime, now);
            if (timesError is not null)
                return Results.BadRequest(new { message = timesError });

            // A6: kategorin måste finnas i den fasta listan (tabellen categories)
            if (!await repository.CategoryExists(data.CategoryId))
                return Results.BadRequest(new { message = "Unknown category." });

            // A4: utelämnad starttid betyder att auktionen startar direkt
            var startTime = data.StartTime ?? now;
            var auction = await repository.Create(data.Name.Trim(), data.Description, data.StartPrice,
                startTime, data.EndTime, data.CategoryId, sellerId.Value);
            return Results.Created($"/api/auctions/{auction.Id}", auction);
        });
    }
}
