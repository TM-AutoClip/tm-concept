using Microsoft.Extensions.Logging;
using TMConcept.Core.Keys;
using TMConcept.Core.Providers;

namespace TMConcept.Core.Speech;

/// <summary>The contract of <see cref="AccountVoiceLibrary"/> (code layout 3: every service of Core is bound to an interface and reached through it).</summary>
public interface IAccountVoiceLibrary
{
    /// <summary>Raised (on any thread) with the provider code when its list changed.</summary>
    event EventHandler<string>? Changed;

    /// <summary>Whether <paramref name="provider"/> lists account voices.</summary>
    bool Supports(string provider);

    /// <summary>The account voices of <paramref name="provider"/> as last read (empty before <see cref="LoadAsync"/> or without a list).</summary>
    IReadOnlyList<AccountVoice> Voices(string provider);

    /// <summary>
    /// Whether a shown picker should read <paramref name="provider"/> again (never tried in this run, or longer ago than
    /// <see cref="RefreshEvery"/>).
    /// </summary>
    bool IsDue(string provider);

    /// <summary>Reads the saved lists once per run (database work, off the window's thread by the database layer).</summary>
    Task LoadAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Reads the account voices of <paramref name="provider"/> with its key (the last that passed its test, else the first) and saves them.
    /// Never throws for a provider failure: the result says why and the list stays as it was.
    /// </summary>
    Task<AccountVoiceRefresh> RefreshAsync(string provider, CancellationToken cancellationToken);
}
