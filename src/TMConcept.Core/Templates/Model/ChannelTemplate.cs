namespace TMConcept.Core.Templates;

/// <summary>
/// A ready channel template (embedded file <c>Templates/&lt;category&gt;/&lt;id&gt;.json</c>, read-only). "Apply template" copies its texts
/// into a profile; the template itself never changes and a later template change never changes a profile.
/// </summary>
public sealed class ChannelTemplate : IChannelTemplate
{
    /// <summary>Id ("history.byzantine").</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>Category name.</summary>
    public LocalizedText Category { get; set; } = new();

    /// <summary>Template name.</summary>
    public LocalizedText Name { get; set; } = new();

    /// <summary>Suggested channel name.</summary>
    public LocalizedText ChannelName { get; set; } = new();

    /// <summary>Channel concept (vision, goal, what the videos are like, tone, avoid).</summary>
    public LocalizedText Concept { get; set; } = new();

    /// <summary>The content kind it fills in (0.1.72, <see cref="ContentKinds.ContentKindIds"/>; empty = none, taken from the channel content).</summary>
    public string ContentKind { get; set; } = string.Empty;

    /// <summary>"vertical" or "horizontal".</summary>
    public string Format { get; set; } = "vertical";

    /// <summary>Target length in seconds of a vertical video (plan 0.1.90: a template fills both directions like a profile).</summary>
    public int TargetSecondsVertical { get; set; } = Profiles.ProfileLimits.VerticalSecondsStandard;

    /// <summary>Target length in seconds of a horizontal video (plan 0.1.90).</summary>
    public int TargetSecondsHorizontal { get; set; } = Profiles.ProfileLimits.HorizontalSecondsStandard;

    /// <summary>Extra prompt examples.</summary>
    public LocalizedList ExtraPromptExamples { get; set; } = new();
}
