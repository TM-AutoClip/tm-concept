namespace TMConcept.Core.Plans;

/// <summary>
/// The plan prompt's music hint (0.1.45, C4: the template's library music is chosen by the concept; the same call, no call is added): only
/// when the video asks for hints, in the app's words only, so the library's tags can match them.
/// </summary>
public sealed class PlanMusicSection : PlanPromptSectionBase
{
    /// <inheritdoc />
    public override int Order => 40;

    /// <inheritdoc />
    protected override string Write(PlanPromptContext context) => !context.Music
        ? string.Empty
        : "Music: the video has background music from a library. For every scene write \"music\": its \"mood\" (one of "
            + string.Join(", ", Music.MusicTags.Moods) + "), the \"style\" of music that fits the story (one of " + string.Join(", ", Music.MusicTags.Styles)
            + "), its \"tempo\" (" + string.Join(", ", Music.MusicTags.Tempos) + "), \"start\" true on the scene where the music begins (usually scene 1), "
            + "\"end\" true on the scene where it stops (usually the last), and \"transition\" (" + string.Join(" or ", Music.MusicTags.Transitions)
            + ") for how it comes in or goes out there (\"\" elsewhere). Keep one style for the whole film.\n";
}
