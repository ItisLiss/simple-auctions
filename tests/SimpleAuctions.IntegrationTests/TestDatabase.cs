namespace SimpleAuctions.IntegrationTests;

// Återställer testdatabasen till känd testdata (Database/seed.sql) före integrationstesterna.
// Anslutningen läses bara från miljövariabeln, aldrig från user-secrets,
// så att testerna inte råkar köras mot utvecklingsdatabasen.
public static class TestDatabase
{
    public static string ConnectionString =>
        Environment.GetEnvironmentVariable("ConnectionStrings__AuctionDatabase")
        ?? throw new InvalidOperationException(
            "Sätt miljövariabeln ConnectionStrings__AuctionDatabase till testdatabasen innan integrationstesterna körs. Se docs/databas.md.");

    public static Task Reset()
    {
        // Inte byggd än (TDD, röd).
        return Task.CompletedTask;
    }
}
