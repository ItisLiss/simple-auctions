namespace SimpleAuctions.DTOs;

// StartTime är frivillig. Utelämnad starttid betyder att auktionen startar direkt (A4).
public record CreateAuctionDto(
    string Name,
    string Description,
    decimal StartPrice,
    DateTimeOffset? StartTime,
    DateTimeOffset EndTime,
    int CategoryId);
