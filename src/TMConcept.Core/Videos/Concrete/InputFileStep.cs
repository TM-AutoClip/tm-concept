using System.Text.Json;
using TMConcept.Core.Render;

namespace TMConcept.Core.Videos;

/// <summary>
/// The kept input.json of a version and its edited script when there is one (a version folder step, 0.1.88). The kept input has the real
/// captions also when the engine got none (subtitles off): a later version and the Produced page's narration read them from there.
/// </summary>
public sealed class InputFileStep : IAssemblyStep
{
    /// <inheritdoc />
    public async Task RunAsync(VersionAssembly assembly, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        var save = assembly.Save;
        await File.WriteAllTextAsync(Path.Combine(assembly.Folder, VideoFolders.Source, VideoFolders.InputFile), RenderInputBuilder.ToJson(save.Input), cancellationToken)
            .ConfigureAwait(false);
        if (save.Script is { } script)
        {
            await File.WriteAllTextAsync(Path.Combine(assembly.Folder, VideoFolders.ScriptFile), JsonSerializer.Serialize(script.ToList(), CoreJsonContext.Default.ListString),
                cancellationToken).ConfigureAwait(false);
        }
    }
}
