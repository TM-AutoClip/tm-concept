using System.Text;
using TMConcept.Core.Render;

namespace TMConcept.Core.Videos;

/// <summary>
/// One line per scene: its time, visual, caption (none when subtitles are off: the captions are left out on purpose), image and the
/// transition's code words.
/// </summary>
public sealed class CodeUserScenesSection : VideoCodeUserSectionBase
{
    /// <inheritdoc />
    public override int Order => 50;

    /// <inheritdoc />
    protected override string Write(RenderInput input, string frame)
    {
        var text = new StringBuilder();
        foreach (var scene in input.Scenes)
        {
            text.Append(C, $"Scene {scene.Number}: {scene.StartSeconds:0.##}–{scene.StartSeconds + scene.DurationSeconds:0.##} s; visual «{Clean(scene.Visual)}»")
                .Append(scene.Caption.Length > 0 ? $"; caption «{Clean(scene.Caption)}»" : string.Empty)
                .Append(scene.Image.Length > 0 ? $"; image \"{scene.Image}\"" : string.Empty)
                .Append(Markers.MarkerCatalog.OfTransition(scene.Transition) is { CodeWords.Length: > 0 } marker ? "; " + marker.CodeWords : string.Empty)
                .Append('\n');
        }

        return text.ToString();
    }
}
