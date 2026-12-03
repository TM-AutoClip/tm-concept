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
        return SaveAsync(SettingKeys.MusicPageForm, Document(form), CoreJsonContext.Default.MusicPromptForm, cancellationToken);
    }

    // The document is written from the form's values, whatever form the page hands in (review of music 2: the contract carries the interface).
    private static MusicPromptForm Document(IMusicPromptForm form) => new()
    {
        Prompt = form.Prompt,
        Negative = form.Negative,
        FocusThemes = [.. form.FocusThemes],
        ExcludedThemes = [.. form.ExcludedThemes],
        Genre = form.Genre,
        Subgenre = form.Subgenre,
        Moods = [.. form.Moods],
        Instruments = [.. form.Instruments],
        Bpm = form.Bpm,
        GenreMinBpm = form.GenreMinBpm,
        GenreMaxBpm = form.GenreMaxBpm,
        Key = form.Key,
        Vocal = form.Vocal,
        Structure = form.Structure,
        Instrumental = form.Instrumental,
        Lyrics = form.Lyrics,
        LyricsLanguage = form.LyricsLanguage,
    };
}
