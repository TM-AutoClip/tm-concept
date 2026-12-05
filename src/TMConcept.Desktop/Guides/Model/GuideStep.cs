namespace TMConcept.Desktop.Guides;

/// <summary>One step of a step-by-step guide (plan 0.1.98; see <see cref="IGuideStep"/>).</summary>
public sealed record GuideStep(string TitleKey, string TextKey, Uri? Link = null) : IGuideStep;
