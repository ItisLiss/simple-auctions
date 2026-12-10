namespace SimpleAuctions.IntegrationTests;

// Alla testklasser som använder testdatabasen ska ha [Collection(DatabaseCollection.Name)].
// xUnit kör annars testklasser samtidigt, och två samtidiga TestDatabase.Reset() krockar
// (till exempel "Duplicate entry '1' for key 'categories.PRIMARY'").
[CollectionDefinition(Name, DisableParallelization = true)]
public class DatabaseCollection
{
    public const string Name = "Database";
}
