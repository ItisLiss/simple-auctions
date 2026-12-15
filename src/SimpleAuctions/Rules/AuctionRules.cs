namespace SimpleAuctions.Rules;

// Regler för att skapa en auktion (A1–A9 i docs/auktionsregler.md).
// Returnerar null om värdet är giltigt, annars ett felmeddelande på engelska.
public static class AuctionRules
{
    public const decimal MinimumStartPrice = 25m;
    public const decimal MaximumStartPrice = 10_000_000m;

    public static string? ValidateStartPrice(decimal startPrice)
    {
        // A3: minst 25 kr. Exakt 25 kr är godkänt.
        if (startPrice < MinimumStartPrice)
            return "Start price must be at least 25 SEK.";

        // A3: högst 10 000 000 kr. Exakt 10 000 000 kr är godkänt.
        if (startPrice > MaximumStartPrice)
            return "Start price must be at most 10 000 000 SEK.";

        // A3: högst två decimaler, samma kontroll som för bud (BidRules)
        if (decimal.Round(startPrice, 2) != startPrice)
            return "Start price must have at most two decimal places.";

        return null;
    }

    public const int MaximumDescriptionLength = 2000;

    public static string? ValidateDescription(string? description)
    {
        // A2: obligatorisk. Saknad (null) och bara blanksteg räknas som tom.
        if (string.IsNullOrWhiteSpace(description))
            return "Description is required.";

        // A2: högst 2000 tecken. Exakt 2000 är godkänt.
        if (description.Length > MaximumDescriptionLength)
            return $"Description must be at most {MaximumDescriptionLength} characters.";

        return null;
    }

    // A4: en starttid högst så här långt bakåt räknas som "nu", eftersom tiden från
    // klienten hinner bli lite gammal innan servern tar emot den (L74)
    public static readonly TimeSpan StartTimeTolerance = TimeSpan.FromMinutes(1);
    public static readonly TimeSpan MinimumDuration = TimeSpan.FromHours(1);
    public static readonly TimeSpan MaximumDuration = TimeSpan.FromDays(30);

    // A4 och A5. Utelämnad starttid betyder att auktionen startar nu.
    // Klockan skickas in, så att testerna kan bestämma vad klockan är.
    public static string? ValidateTimes(DateTimeOffset? startTime, DateTimeOffset endTime, DateTimeOffset now)
    {
        // Tom i det röda steget, så att testerna bygger och faller på sina assert
        return null;
    }
}
