namespace TMConcept.Core.Plans;

/// <summary>
/// What the plan rules (<see cref="IPlanRule"/>) need to know besides the answer: every scene as the plan call was told (length, sentences),
/// whether each scene has a generated picture, whether subtitles are on (then the bottom quarter is theirs), the narration tempo in effect (its
/// targets, <see cref="TempoTargetRule"/>, 0.1.42) and the video's motion (the profile's look; a calm or lively motion wins over the tempo's
/// targets). S6: the tempo and the motion are their profiles (<see cref="Speech.ITempoCatalog"/>, <see cref="Styles.IMotionCatalog"/>).
/// <paramref name="Target"/> (S1, 0.1.52): a reference video's targets, used instead of the tempo's and checked both ways; null = the tempo's.
/// <paramref name="TextBottom"/> (0.1.71): the lowest y of a box or text point with subtitles on, the frame's
/// (<see cref="Frames.SubtitleBand.TextTop"/>: 0.75 tall, 0.7 wide).
/// </summary>
public sealed record PlanCheck(IReadOnlyList<PlanScene> Scenes, IReadOnlyList<bool> Pictures, bool Subtitles,
    Speech.ITempoProfile Tempo, Styles.IMotionProfile Motion, Speech.TempoTarget? Target = null, double TextBottom = PlanLimits.SubtitleTop) : IPlanCheck;
