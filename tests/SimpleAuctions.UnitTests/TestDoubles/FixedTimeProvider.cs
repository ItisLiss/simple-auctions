namespace SimpleAuctions.UnitTests.TestDoubles;

// Testdubbel (stub) för klockan: säger alltid samma tid.
// Då ger testet samma resultat oavsett när det körs.
public class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}
