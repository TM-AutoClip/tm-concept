namespace TMConcept.Core.Frames;

/// <summary>
/// What a picture's shape (tall portrait, wide landscape) means for the prompts, in one place (0.1.71, report "concept-konu-istem-yatay" §5.2
/// C-E, G; before, the plan, the image prompt and the video code were told only the size or nothing, so a wide video was planned and composed
/// as if it were tall). A new shape (square) is a new class registered in DI and read through <see cref="IFrameShapeCatalog"/>; no prompt
/// branches on the format.
/// </summary>
public interface IFrameShape
{
    /// <summary>The profile format this shape is made for.</summary>
    Profiles.VideoFormat Format { get; }

    /// <summary>
    /// The shape's key ("vertical", "horizontal"; review 1 Dec 2026, §36): the word the prompt templates give the format (<c>@vertical</c>,
    /// <c>@horizontal</c>) and the suffix of the shape's interface texts (<c>inspire.draft.&lt;key&gt;</c>). Before, each prompt picked the
    /// word with a ternary on the format; a new shape now brings its own key and the templates their line.
    /// </summary>
    string Key { get; }

    /// <summary>
    /// The render size of this shape (1080×1920 tall, 1920×1080 wide) scaled by <paramref name="scale"/>, both sides even (H.264 rejects odd
    /// sizes). Moved here from <c>RenderInputBuilder.Size(format)</c>, which picked it with a ternary on the format.
    /// </summary>
    (int Width, int Height) Size(double scale = 1);

    /// <summary>
    /// The size of this shape's cover (plan 0.1.93): 1080×1920 tall (Shorts), 1920×1080 wide. Read through the shape so no code picks it with
    /// a branch on the direction.
    /// </summary>
    (int Width, int Height) CoverSize { get; }

    /// <summary>
    /// How the channel prompt names a channel's videos of this shape ("vertical short video" / "dikey kısa video"); <paramref name="turkish"/>
    /// = the Turkish prompt.
    /// </summary>
    string VideoName(bool turkish);

    /// <summary>
    /// The longest target length (seconds) of a video of this shape (release 4: a tall video stays a Short of at most three minutes, a wide one
    /// may be a long video of up to 15 minutes; the profile editors and the channel draft check it).
    /// </summary>
    int SecondsMax { get; }

    /// <summary>
    /// The standard target length (seconds) of a video of this shape (plan 0.1.90; a number, never a model): a new profile's length of this
    /// shape and the one an older profile gets for the shape it was not made in (data step of <c>Version0190</c>).
    /// </summary>
    int SecondsStandard { get; }

    /// <summary>
    /// <paramref name="profile"/>'s own target length of this shape (plan 0.1.90: a profile carries one per direction). Read through the shape
    /// so no code picks the field with a branch on the direction; a job's length is read through <c>IJobShape</c>.
    /// </summary>
    int SecondsOf(Profiles.IProfile profile);

    /// <summary>Writes <paramref name="seconds"/> as <paramref name="profile"/>'s target length of this shape (plan 0.1.90).</summary>
    void WriteSeconds(Profiles.Profile profile, int seconds);

    /// <summary>Whether a picture of <paramref name="width"/>×<paramref name="height"/> has this shape.</summary>
    bool Fits(int width, int height);

    /// <summary>The scene plan's frame line (size, ratio, how boxes, maps and timelines use the frame); one line without a line break.</summary>
    string PlanLine(VideoFrame frame);

    /// <summary>The image prompt's composition line (the size itself goes to the image model); one line without a line break.</summary>
    string ImageLine { get; }

    /// <summary>
    /// The video code's frame line (size, ratio, layout across the frame and, with <paramref name="subtitles"/>, the bottom share kept free for
    /// them); one line without a line break.
    /// </summary>
    string CodeLine(VideoFrame frame, bool subtitles);
}
