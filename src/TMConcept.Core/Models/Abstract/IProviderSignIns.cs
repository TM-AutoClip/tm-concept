using TMConcept.Core.Keys;

namespace TMConcept.Core.Models;

/// <summary>
/// The sign-ins of the online providers (0.1.47, <see cref="IProviderSignIn"/>: "Sign in with Google" for Google Cloud): a provider used
/// through a sign-in counts as having a working key while signed in (code layout 3: one place for the online key source and the key gate).
/// </summary>
public interface IProviderSignIns
{
    /// <summary>The sign-in of <paramref name="provider"/> the user is signed in with now; null when none.</summary>
    Task<IProviderSignIn?> SignedInAsync(string provider, CancellationToken cancellationToken);
}
