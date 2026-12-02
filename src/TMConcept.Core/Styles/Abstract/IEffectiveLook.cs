namespace TMConcept.Core.Styles;

/// <summary>The read side of <see cref="EffectiveLook"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IEffectiveLook
{
    /// <summary>See <see cref="EffectiveLook.Style"/>.</summary>
    DrawStyleDefinition Style { get; }

    /// <summary>See <see cref="EffectiveLook.Words"/>.</summary>
    string Words { get; }

    /// <summary>The style is chosen per video and no preset was chosen (the model's words, or nothing yet).</summary>
    bool ModelChooses { get; }

    /// <summary>The style's transition families, in order of preference (empty = the tempo's own).</summary>
    IReadOnlyList<string> Families { get; }

    /// <summary>The style's known pitfalls for the scene plan.</summary>
    IReadOnlyList<string> Pitfalls { get; }

    /// <summary>How the scenes are adapted to a storytelling style (empty for a plain one).</summary>
    string SceneGuidance { get; }
}
