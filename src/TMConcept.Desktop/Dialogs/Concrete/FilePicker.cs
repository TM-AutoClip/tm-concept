using TMConcept.Core.References;
using TMConcept.Core.Styles;
using TMConcept.Desktop.Startup;

namespace TMConcept.Desktop.Dialogs;

/// <inheritdoc cref="IFilePicker" />
public sealed class FilePicker(IFileDialogs dialogs) : IFilePicker
{
    /// <inheritdoc />
    public Task<string?> PickMusicFileAsync() => dialogs.OpenAsync("styles.music.pick", "styles.music.filter", MusicSources.FilePatterns);

    /// <inheritdoc />
    public Task<string?> PickReferenceVideoAsync() => dialogs.OpenAsync("styles.reference.pick", "styles.reference.filter", ReferenceLimits.VideoFilePatterns);
}
