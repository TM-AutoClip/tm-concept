namespace TMConcept.Core.PromptStyles;

/// <summary>The read side of <see cref="PromptGuide"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IPromptGuide
{
    /// <summary>See <see cref="PromptGuide.KindKey"/>.</summary>
    string KindKey { get; }

    /// <summary>See <see cref="PromptGuide.Kind"/>.</summary>
    string Kind { get; }

    /// <summary>See <see cref="PromptGuide.StyleKey"/>.</summary>
    string StyleKey { get; }

    /// <summary>See <see cref="PromptGuide.TemplateSuffix"/>.</summary>
    string TemplateSuffix { get; }

    /// <summary>See <see cref="PromptGuide.Length"/>.</summary>
    Lengths.IVideoLength Length { get; }

    /// <summary>See <see cref="PromptGuide.Frame"/>.</summary>
    Frames.IFrameShape Frame { get; }

    /// <summary>See <see cref="PromptGuide.Seconds"/>.</summary>
    int Seconds { get; }

    /// <summary>See <see cref="PromptGuide.MaxConceptsPerCall"/>.</summary>
    int MaxConceptsPerCall { get; }
}
