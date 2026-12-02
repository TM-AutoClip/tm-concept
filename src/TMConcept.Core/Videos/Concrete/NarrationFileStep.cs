using TMConcept.Core.Subtitles;

namespace TMConcept.Core.Videos;

/// <summary>
/// The narration text of a version (a version folder step, 0.1.88): always kept (it was a choice until 0.1.6), a later version reads it
/// again, edited or with another voice.
/// </summary>
public sealed class NarrationFileStep(INarrationScript script) : IAssemblyStep
{
    /// <inheritdoc />
    public async Task RunAsync(VersionAssembly assembly, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        var save = assembly.Save;
        await File.WriteAllTextAsync(Path.Combine(assembly.Folder, VideoFolders.NarrationFile), script.Text(save.Title, save.Profile.ContentLanguage,
            assembly.SceneTexts), cancellationToken).ConfigureAwait(false);
    }
}
