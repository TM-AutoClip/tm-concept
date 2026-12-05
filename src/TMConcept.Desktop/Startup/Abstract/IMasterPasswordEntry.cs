using TMConcept.Storage.Keys;

namespace TMConcept.Desktop.Startup;

/// <summary>
/// The master password the user typed on the first-run or unlock page, handed to the vault's next request (<see cref="IMasterPasswordSource"/>):
/// the role those pages take instead of the class (group audit "kod düzeni", 0.1.95).
/// </summary>
public interface IMasterPasswordEntry : IMasterPasswordSource
{
    /// <summary>Sets the password for the next request.</summary>
    void Provide(string password);
}
