using SimpleAuctions.Repositories;

namespace SimpleAuctions.Endpoints;

public static class AdminEndpoints
{
    public static void MapAdminEndpoints(this WebApplication app)
    {
        // Avbryta auktion (U5). Endast admin (U4). Ger 401, 403, 404, 409 eller 204.
        // TDD: test för att auktionen faktiskt blir avbruten (204) läggs till när API-testerna kan återställa databasen.
        app.MapPost("/api/auctions/{id:int}/cancel", async (int id, HttpContext context,
            UserRepository users, AuctionRepository auctions) =>
        {
            int? userId = context.Session.GetInt32("UserId");
            if (userId is null) return Results.Unauthorized();
            var user = await users.GetById(userId.Value);
            if (user is null || !user.IsAdmin) return Results.StatusCode(403);
            var auction = await auctions.GetById(id);
            if (auction is null) return Results.NotFound();
            if (!await auctions.Cancel(id))
                return Results.Conflict(new { message = "This auction has already ended or been cancelled." });
            return Results.NoContent();
        });
    }
}
