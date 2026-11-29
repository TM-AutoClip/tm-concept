namespace TMConcept.Core.Plans;

/// <summary>
/// What the plan prompt's system text is written for (S6 of the code layout report, B20): the video's motion and the tempo in effect (their
/// profiles), the drawing style's transition families (<see cref="Styles.DrawStyleDefinition.Families"/>, empty = none), whether each scene
/// also gets a music hint (0.1.45, C4) and a reference video's targets instead of the tempo's (S1, 0.1.52; null = the tempo's).
/// </summary>
public sealed record PlanPromptContext(Styles.IMotionProfile Motion, Speech.ITempoProfile Tempo, IReadOnlyList<string> StyleFamilies, bool Music = false,
    Speech.TempoTarget? Target = null);
