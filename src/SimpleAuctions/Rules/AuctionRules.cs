namespace SimpleAuctions.Rules;

// Regler för att skapa en auktion (A1–A9 i docs/auktionsregler.md).
// Returnerar null om värdet är giltigt, annars ett felmeddelande på engelska.
public static class AuctionRules
{
    public const decimal MinimumStartPrice = 25m;

    public static string? ValidateStartPrice(decimal startPrice)
    {
        // A3: minst 25 kr. Exakt 25 kr är godkänt.
        if (startPrice < MinimumStartPrice)
            return "Start price must be at least 25 SEK.";

        return null;
    }
}
