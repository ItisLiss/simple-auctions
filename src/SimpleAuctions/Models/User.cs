namespace SimpleAuctions.Models;
// Admin kan inte sättas via API:et, därav = false här.
public record User(int Id, string Email, string PasswordHash, bool IsAdmin = false);
