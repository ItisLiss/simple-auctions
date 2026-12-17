namespace SimpleAuctions.Models;

// Resultatet för användaren på en auktion i "Mina bud" (U7).
public enum MyBidResult
{
    Leading,  // pågående, användaren har högsta budet
    Outbid,   // pågående, någon annan leder
    Won,      // avslutad, användaren vann
    Lost      // avslutad med annan vinnare, eller avbruten (V4)
}