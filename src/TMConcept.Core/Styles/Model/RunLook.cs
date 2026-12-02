namespace TMConcept.Core.Styles;

/// <summary>
/// The style the model chose for one video when the profile left it to the AI (<see cref="DrawStyle.Auto"/>; S1, 28 Nov 2026): a preset of
/// <see cref="DrawStyles"/>, or its own short description when none fitted. A result of the run, kept next to the frozen choices
/// (<see cref="VideoSettings.Run"/>) so a new version draws the same; it never changes the profile's choice.
/// </summary>
public sealed record RunLook : IRunLook
{
    /// <summary>The preset the model chose; null = none (the profile's style stays, or <see cref="Words"/> describe one).</summary>
    public DrawStyle? Preset { get; init; }

    /// <summary>The model's own description of the style when no preset fitted; empty otherwise.</summary>
    public string Words { get; init; } = string.Empty;
}
