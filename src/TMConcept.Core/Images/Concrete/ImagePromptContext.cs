using TMConcept.Core.Profiles;
using TMConcept.Core.Scenes;
using TMConcept.Core.Text;

namespace TMConcept.Core.Images;

/// <summary>
/// The context of a video's image prompts from the profile, the scenes and the template (0.1.72). The channel content goes in whole up to
/// <see cref="ChannelMax"/> characters (the period and region are written in it: §15 keeps them out of the form), each narration as its first
/// sentence up to <see cref="NarrationMax"/> characters (the line the picture stands under), the palette as its colours.
/// </summary>
public sealed class ImagePromptContext(PromptStyles.IPromptGuidance guidance, Styles.IStyleResolver styles) : IImagePromptContext
{
    /// <summary>The most characters of the channel content sent.</summary>
    public const int ChannelMax = 500;

    /// <summary>The most characters of one scene's narration sentence sent.</summary>
    public const int NarrationMax = 180;

    /// <inheritdoc />
    public ImagePromptExtras For(Profile profile, IReadOnlyList<Scene> scenes, Styles.IVideoSettings? settings, bool music, Music.IMusicGuide? guide = null)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(scenes);
        var palette = settings is null ? string.Empty : Words(styles.Palette(settings));
        return new ImagePromptExtras(scenes.Select(s => FirstSentence(s.Narration)).ToList(), TextClean.OneLine(profile.ConceptText, ChannelMax),
            guidance.KindLines(profile.ContentKind, ContentKinds.PromptPart.Image), palette, music, music ? guide : null,
            guidance.KindLines(profile.ContentKind, ContentKinds.PromptPart.Look));
    }

    /// <summary>The first sentence of a narration (the whole line when it has no sentence end), cut to <see cref="NarrationMax"/>.</summary>
    public static string FirstSentence(string? narration)
    {
        var line = TextClean.OneLine(narration, 1000);
        var end = line.IndexOfAny(['.', '!', '?', '…']);
        return TextClean.OneLine(end > 0 ? line[..(end + 1)] : line, NarrationMax);
    }

    private static string Words(Styles.VideoPalette palette) =>
        $"{(palette.Light ? "light" : "dark")} palette: background {palette.Background}, surface {palette.Surface}, accents {palette.Accent} and {palette.Accent2}";
}
