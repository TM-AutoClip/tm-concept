using Microsoft.Extensions.Logging;

namespace TMConcept.Core.Keys;

/// <summary>
/// <see cref="IKeySavedFollowUp"/> over every account list of the app (<see cref="IAccountListLibrary"/> from the container: the account
/// voices, the account models): each list of the provider is read again in the background; a failure is logged, never shown as the save's.
/// A new kind of account list = a new library registered as <see cref="IAccountListLibrary"/>, nothing here changes.
/// </summary>
public sealed class AccountListFollowUp(IEnumerable<IAccountListLibrary> libraries, ILogger<AccountListFollowUp> logger) : IKeySavedFollowUp
{
    private readonly IReadOnlyList<IAccountListLibrary> _libraries = libraries.ToList();

    /// <inheritdoc />
    public Task Saved(string provider) =>
        Task.WhenAll([.. _libraries.Where(l => l.Supports(provider)).Select(library => Task.Run(() => ReadAgainAsync(library, provider)))]);

    private async Task ReadAgainAsync(IAccountListLibrary library, string provider)
    {
        try
        {
            await library.ReadAgainAsync(provider, CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            logger.LogWarning(ex, "A list of the {Provider} account could not be read after the key was saved", provider);
        }
    }
}
