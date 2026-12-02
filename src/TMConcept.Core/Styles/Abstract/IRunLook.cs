namespace TMConcept.Core.Styles;

/// <summary>The read side of <see cref="RunLook"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IRunLook
{
    /// <summary>The preset the model chose; null = none (the profile's style stays, or <see cref="Words"/> describe one).</summary>
    DrawStyle? Preset { get; }

    /// <summary>The model's own description of the style when no preset fitted; empty otherwise.</summary>
    string Words { get; }
}
