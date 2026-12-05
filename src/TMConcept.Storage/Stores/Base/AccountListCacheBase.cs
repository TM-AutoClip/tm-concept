using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using TMConcept.Storage.Database;

namespace TMConcept.Storage.Stores;

/// <summary>
/// The shared body of a list read from the user's account at a provider and kept in the settings table (no schema change): one row per
/// provider under the kind's prefix, the last list as JSON. Only a cache: a damaged row reads as none and the list is read again from the
/// account; a write is not a change of the user's settings (<see cref="AnnouncesWrites"/> is false). Each kind of list has its own store
/// (<see cref="AccountVoiceCache"/>, <see cref="AccountModelCache"/>, plan 0.1.96) with its own contract.
/// </summary>
public abstract class AccountListCacheBase(ConceptDatabase database) : SettingDocumentStoreBase(database)
{
    /// <inheritdoc />
    /// <remarks>The lists are read again from the account in the background: not a change of the user's settings.</remarks>
    public override bool AnnouncesWrites => false;

    /// <summary>The saved list under <paramref name="name"/>; null when none was saved or it is damaged.</summary>
    protected Task<List<T>?> ListAsync<T>(string name, JsonTypeInfo<List<T>> type, CancellationToken cancellationToken) =>
        Database.ReadAsync<List<T>?>(async db =>
        {
            try
            {
                return await ReadAsync(db, name, type, cancellationToken).ConfigureAwait(false);
            }
            catch (JsonException)
            {
                return null;
            }
        }, cancellationToken);
}
