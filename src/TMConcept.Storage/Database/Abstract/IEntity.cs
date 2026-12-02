namespace TMConcept.Storage.Database;

/// <summary>
/// A row type of the database that the storage itself owns (0.1.83, code layout; the app's own entities live in Core). It marks what EF Core
/// maps to a table or reads from one: the rows have no member in common (each has its own key), so this contract only names the role. It
/// changes nothing in the model: the test "no pending model changes" (SchemaUpgradeTests) checks that.
/// </summary>
public interface IEntity;
