using MySqlConnector;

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

    public static async Task Reset()
    {
        // GitHub Actions sätter CI=true
        var isCi = Environment.GetEnvironmentVariable("CI") == "true";
        EnsureSafeToReset(ConnectionString, isCi);

        await using var connection = new MySqlConnection(ConnectionString);
        await connection.OpenAsync();

        // DELETE i stället för TRUNCATE: TRUNCATE kräver behörigheten DROP, som auctionuser inte har.
        // Ordningen följer de främmande nycklarna: det som pekar på något raderas först.
        await using (var delete = new MySqlCommand(
            "DELETE FROM bids; DELETE FROM auctions; DELETE FROM users; DELETE FROM categories;", connection))
        {
            await delete.ExecuteNonQueryAsync();
        }

        // seed.sql anger id:n uttryckligen, så de blir desamma varje gång trots att DELETE inte nollställer AUTO_INCREMENT.
        await using var seed = new MySqlCommand(await File.ReadAllTextAsync(FindDatabaseFile("seed.sql")), connection);
        await seed.ExecuteNonQueryAsync();
    }

    // Kör en SQL-fil ur mappen Database mot testdatabasen, t.ex. categories.sql.
    // Samma skydd som Reset, så att den aldrig körs mot utvecklingsdatabasen.
    public static async Task RunSqlFile(string fileName)
    {
        var isCi = Environment.GetEnvironmentVariable("CI") == "true";
        EnsureSafeToReset(ConnectionString, isCi);

        await using var connection = new MySqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(await File.ReadAllTextAsync(FindDatabaseFile(fileName)), connection);
        await command.ExecuteNonQueryAsync();
    }

    // Stoppar återställningen om databasen inte är en testdatabas (namnet slutar på _test).
    // I CI är databasen en engångscontainer som slängs efter körningen, så där är det alltid tillåtet.
    public static void EnsureSafeToReset(string connectionString, bool isCi)
    {
        if (isCi)
        {
            return;
        }

        var database = new MySqlConnectionStringBuilder(connectionString).Database;
        if (!database.EndsWith("_test", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Testerna får bara återställa en testdatabas (namnet ska sluta på _test), inte '{database}'. Se docs/databas.md.");
        }
    }

    // Går uppåt från mappen där testerna körs (bin/Debug/...) tills filen i Database hittas,
    // så att SQL-filerna bara finns på ett ställe.
    private static string FindDatabaseFile(string fileName)
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            var path = Path.Combine(directory.FullName, "Database", fileName);
            if (File.Exists(path))
            {
                return path;
            }
        }

        throw new FileNotFoundException($"Hittade inte Database/{fileName} i någon mapp ovanför testerna.");
    }
}
