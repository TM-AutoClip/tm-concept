namespace TMConcept.Core.Images;

/// <summary>
/// What the image prompt step knows beyond the on-screen lines (0.1.72, report "concept-konu-istem-yatay" §4): each scene's narration sentence
/// (what the picture is about, not only what it shows), the channel content (its period, region and world, so a Byzantine channel gets
/// Byzantine clothing), the content kind's image line, the video's palette words and whether the same call also chooses the music of a video
/// the app does not plan (<see cref="Music"/>; no new call). Empty texts are left out of the prompt. <see cref="Kind"/> says only what to show
/// (period, objects, accuracy); <see cref="Look"/> is the kind's suggested look, used only when the video has no illustration style, so a
/// template's style is never contradicted. <see cref="MusicGuide"/> (music 4, 3 Dec 2026): with <see cref="Music"/>, the generated piece's
/// music model guide; the call then also asks the piece's details in the model's terms (null = library music).
/// </summary>
public sealed record ImagePromptExtras(IReadOnlyList<string> Narration, string Channel, string Kind, string Palette, bool Music,
    TMConcept.Core.Music.IMusicGuide? MusicGuide, string Look = "") : IImagePromptExtras
{
    /// <summary>Nothing beyond the on-screen lines (the prompt as before 0.1.72).</summary>
    public static ImagePromptExtras None { get; } = new([], string.Empty, string.Empty, string.Empty, false, null);
}
