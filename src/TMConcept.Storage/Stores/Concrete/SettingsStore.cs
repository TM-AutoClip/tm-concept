using TMConcept.Core.Settings;
using TMConcept.Storage.Database;

namespace TMConcept.Storage.Stores;

/// <summary><see cref="ISettingsStore"/>: one JSON document.</summary>
public sealed class SettingsStore(ConceptDatabase database) : SettingDocumentStoreBase(database), ISettingsStore
{
    /// <summary>The key of the settings document (the schema steps that carry its data read it too).</summary>
    internal const string Key = SettingKeys.App;

    /// <inheritdoc />
    public async Task<AppSettings> GetAsync(CancellationToken cancellationToken) =>
        await GetAsync(Key, StorageJsonContext.Default.AppSettings, cancellationToken).ConfigureAwait(false) ?? new AppSettings();

    /// <inheritdoc />
    public Task SaveAsync(AppSettings settings, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return SaveAsync(Key, settings, StorageJsonContext.Default.AppSettings, cancellationToken);
    }
}
