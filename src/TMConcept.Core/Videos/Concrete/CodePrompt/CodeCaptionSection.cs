namespace TMConcept.Core.Videos;

/// <summary>
/// The narration on screen. With subtitles they are burned in after the render, so the code never draws the caption and keeps the bottom
/// free; without subtitles there is no narration text on screen at all: up to v7 the model was allowed to show the caption "small at the
/// bottom", so a video made with subtitles off still showed the narration (the developer's report, 16 Nov 2026).
/// </summary>
public sealed class CodeCaptionSection : VideoCodePromptSectionBase
{
    private const string WithSubtitles = """
        Subtitles are burned into the bottom of the finished video afterwards: NEVER draw the caption (narration) text yourself, and keep the
        bottom of the frame free of text and important shapes (how much is given with the frame, before the scenes).
        """;

    private const string WithoutSubtitles = """
        There are NO subtitles in this video, by the user's choice: NEVER draw the caption (narration) text or any part of it, in any size
        or place, and never write the spoken sentences into the code; the narration is left out of the input on purpose. Short titles,
        labels, numbers or years that belong to a scene's visual idea are fine.
        """;

    /// <inheritdoc />
    public override int Order => 50;

    /// <inheritdoc />
    protected override string? Write(VideoCodeContext context) => context.Subtitles ? WithSubtitles : WithoutSubtitles;
}
