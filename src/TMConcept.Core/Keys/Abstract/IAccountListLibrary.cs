namespace TMConcept.Core.Keys;

/// <summary>
/// What every list read from the user's account at a provider has in common (plan 0.1.96: the account voices of 0.1.47 and the account
/// models): which providers list one and reading the saved copies once per run.
/// </summary>
public interface IAccountListLibrary
{
    /// <summary>Whether <paramref name="provider"/> lists items of the user's account.</summary>
    bool Supports(string provider);

    /// <summary>Reads the saved lists once per run (database work, off the window's thread by the database layer).</summary>
    Task LoadAsync(CancellationToken cancellationToken);

    /// <summary>Reads the list of <paramref name="provider"/> again (the outcome is logged; a failure keeps the last list).</summary>
    Task ReadAgainAsync(string provider, CancellationToken cancellationToken);
}
