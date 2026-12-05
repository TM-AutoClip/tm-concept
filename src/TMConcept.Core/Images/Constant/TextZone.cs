namespace TMConcept.Core.Images;

/// <summary>
/// A horizontal band of a picture (plan 0.1.93, the cover): where the program writes a text layer, and where the cover's subject sits (its
/// risk zone, which the text must not cover). Stored by name in <c>cover.json</c>; a new value goes at the end.
/// </summary>
public enum TextZone
{
    /// <summary>The upper third.</summary>
    Top,

    /// <summary>The middle third.</summary>
    Center,

    /// <summary>The lower third.</summary>
    Bottom,
}
