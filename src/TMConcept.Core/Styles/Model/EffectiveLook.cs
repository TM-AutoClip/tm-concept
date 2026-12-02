namespace TMConcept.Core.Styles;

/// <summary>
/// The look in effect for one video (S7, B18; <see cref="ILookResolver"/>): its style's definition and, for a look chosen per video, the
/// model's own description when no preset fitted (<paramref name="Words"/>, empty otherwise). A look chosen per video with nothing chosen
/// has no pitfalls, transition family or scene guidance (its definition has none).
/// </summary>
public sealed record EffectiveLook(DrawStyleDefinition Style, string Words) : IEffectiveLook
{
    /// <summary>The style is chosen per video and no preset was chosen (the model's words, or nothing yet).</summary>
    public bool ModelChooses => Style.ChosenPerVideo;

    /// <summary>The style's transition families, in order of preference (empty = the tempo's own).</summary>
    public IReadOnlyList<string> Families => Style.Families;

    /// <summary>The style's known pitfalls for the scene plan.</summary>
    public IReadOnlyList<string> Pitfalls => Style.Pitfalls;

    /// <summary>How the scenes are adapted to a storytelling style (empty for a plain one).</summary>
    public string SceneGuidance => Style.SceneGuidance;
}
