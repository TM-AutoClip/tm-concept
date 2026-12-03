namespace TMConcept.Core.Plans;

/// <summary>
/// What the plan prompt's system text is written for (S6 of the code layout report, B20): the video's motion and the tempo in effect (their
/// profiles), the drawing style's transition families (<see cref="Styles.DrawStyleDefinition.Families"/>, empty = none), whether each scene
/// also gets a music hint (0.1.45, C4) and a reference video's targets instead of the tempo's (S1, 0.1.52; null = the tempo's).
/// <paramref name="Frame"/> (0.1.71): the video's picture, its shape and size (<see cref="PlanFrameSection"/>) and how low a box or text point
/// may stand above the subtitles (<see cref="Frames.VideoFrame.TextBottom"/>); null = not known (no frame line, the tall video's 0.75).
/// <paramref name="KindLines"/> (0.1.72): the profile's content kind lines for the plan (<see cref="PlanKindSection"/>); empty = none.
/// <paramref name="Length"/> and <paramref name="Seconds"/> (release 4): the video's length and its seconds (<see cref="PlanLengthSection"/>,
/// the scenes of one plan call); null = not known (a short video's one call, no length line). 0.1.78: the length has no default, a caller
/// that does not know it says so (null). <paramref name="MusicGuide"/> (music 4, 3 Dec 2026): the generated piece's music model guide
/// (<see cref="PlanMusicGuideSection"/>; only with <paramref name="Music"/>); null = none, said by the caller as the length is (review of
/// music 4: no default, a guide is never left out by accident).
/// </summary>
public sealed record PlanPromptContext(Styles.IMotionProfile Motion, Speech.ITempoProfile Tempo, IReadOnlyList<string> StyleFamilies, Lengths.IVideoLength? Length,
    TMConcept.Core.Music.IMusicGuide? MusicGuide, bool Music = false, Speech.TempoTarget? Target = null, Frames.VideoFrame? Frame = null, string KindLines = "",
    double Seconds = 0) : IPlanPromptContext
{
    /// <summary>The lowest y of a box or text point with subtitles on (the frame's, else <see cref="PlanLimits.SubtitleTop"/>).</summary>
    public double TextBottom => Frame?.TextBottom ?? PlanLimits.SubtitleTop;
}
