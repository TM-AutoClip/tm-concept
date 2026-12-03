using TMConcept.Core.Music;
using TMConcept.Core.Render;
using TMConcept.Storage.Database;

namespace TMConcept.Storage.Stores;

/// <summary>
/// <see cref="IMusicFormStore"/>: one settings document (<c>settings</c> row "music-page-form"), so the Müzik üret page's last form needs no
/// schema step and travels with the encrypted database and the settings part of its backups (music 2). Only that page reads it, so a write
/// is not told to the pages that keep settings.
/// </summary>
public sealed class MusicFormStore(ConceptDatabase database) : SettingDocumentStoreBase(database), IMusicFormStore
{
    /// <inheritdoc />
    public override bool AnnouncesWrites => false;

    /// <inheritdoc />
    public async Task<IMusicPromptForm?> LoadAsync(CancellationToken cancellationToken) =>
        await GetAsync(SettingKeys.MusicPageForm, CoreJsonContext.Default.MusicPromptForm, cancellationToken).ConfigureAwait(false);

    /// <inheritdoc />
    public Task SaveAsync(IMusicPromptForm form, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(form);
        // The document is written from the form's values, whatever form the page hands in (review of music 2: the contract carries the interface).
        return SaveAsync(SettingKeys.MusicPageForm, MusicPromptForm.Of(form), CoreJsonContext.Default.MusicPromptForm, cancellationToken);
    }
}
