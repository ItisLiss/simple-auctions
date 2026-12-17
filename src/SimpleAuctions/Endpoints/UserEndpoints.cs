using System.Text.RegularExpressions;
using System.Net.Mail;
using Microsoft.AspNetCore.Identity;
using MySqlConnector;
using SimpleAuctions.DTOs;
using SimpleAuctions.Models;
using SimpleAuctions.Repositories;

namespace SimpleAuctions.Endpoints;

public static class UserEndpoints
{
    public static void MapUserEndpoints(this WebApplication app)
    {
        app.MapPost("/api/users", async (CreateUserDto data, UserRepository repository,
            IPasswordHasher<User> hasher) =>
        {
            string email = data.Email?.Trim().ToLowerInvariant() ?? "";
            string username = data.Username?.Trim() ?? "";
            if (email.Length > 254 || !MailAddress.TryCreate(email, out var address) || address.Address != email
                || string.IsNullOrWhiteSpace(data.Password) || data.Password.Length > 128)
                return Results.BadRequest(new { message = "A valid email and password (1–128 characters) are required." });
            if (username.Length < 4 || username.Length > 50)
                return Results.BadRequest(new { message = "Username must be 4–50 characters." });
            if (!Regex.IsMatch(username, @"^[a-zA-Z0-9åäöÅÄÖ_.\-]+$"))
                return Results.BadRequest(new { message = "Username may only contain letters, digits, _, - and ." });
            var user = new User(0, email, "");
            string hash = hasher.HashPassword(user, data.Password);
            try
            {
                user = await repository.Create(email, username, hash);
                return Results.Created($"/api/users/{user.Id}", new UserResponseDto(user.Id, user.Email));
            }
            catch (MySqlException ex) when (ex.Number == 1062)
            {
                string message = ex.Message.Contains("key 'users.username'")
                    ? "Username is already taken."
                    : "Email is already registered.";
                return Results.Conflict(new { message });
            }
        });
        // Endast egen användare; inga lösenordshashar i API-svaren.
        app.MapGet("/api/users/{id:int}", async (int id, HttpContext context, UserRepository repository) =>
        {
            int? userId = context.Session.GetInt32("UserId");
            if (userId is null) return Results.Unauthorized();
            if (id != userId) return Results.StatusCode(403);
            var user = await repository.GetById(id);
            return user is null ? Results.NotFound() : Results.Ok(new UserResponseDto(user.Id, user.Email));
        });

        // Mina bud (U7). Endast inloggad användare. En rad per auktion, senaste budet först.
        app.MapGet("/api/users/me/bids", async (HttpContext context, BidRepository bids) =>
        {
            int? userId = context.Session.GetInt32("UserId");
            if (userId is null) return Results.Unauthorized();
            var myBids = await bids.GetByBuyer(userId.Value);
            var now = DateTimeOffset.UtcNow;
            return Results.Ok(myBids.Select(bid => MyBidDto.From(bid, userId.Value, now)));
        });
    }
}
