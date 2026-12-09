using SimpleAuctions.Repositories;

namespace SimpleAuctions.Endpoints;

public static class AdminEndpoints
{
    public static void MapAdminEndpoints(this WebApplication app)
    {
        // Avbryta auktion (U5). Endast admin (U4).
        // TDD: inloggning, admin-kontroll och 404 finns. 409 och själva avbrytandet läggs till när det finns tester för det.
        app.MapPost("/api/auctions/{id:int}/cancel", async (int id, HttpContext context,
            UserRepository users, AuctionRepository auctions) =>
        {
            int? userId = context.Session.GetInt32("UserId");
            if (userId is null) return Results.Unauthorized();
            var user = await users.GetById(userId.Value);
            if (user is null || !user.IsAdmin) return Results.StatusCode(403);
            var auction = await auctions.GetById(id);
            if (auction is null) return Results.NotFound();
            return Results.NoContent();
        });
    }
}
