namespace SimpleAuctions.Endpoints;

public static class AdminEndpoints
{
    public static void MapAdminEndpoints(this WebApplication app)
    {
        // Avbryta auktion (U5). Endast admin.
        // TDD: just nu bara inloggningskontrollen. Kontroll av admin och själva avbrytandet läggs till när det finns tester för det.
        app.MapPost("/api/auctions/{id:int}/cancel", (int id, HttpContext context) =>
        {
            int? userId = context.Session.GetInt32("UserId");
            if (userId is null) return Results.Unauthorized();
            return Results.NoContent();
        });
    }
}
