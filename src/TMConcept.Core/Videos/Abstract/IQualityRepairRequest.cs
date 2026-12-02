using TMConcept.Core.Render;
using TMConcept.Core.Speech;

namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="QualityRepairRequest"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IQualityRepairRequest
{
    /// <summary>See <see cref="QualityRepairRequest.Call"/>.</summary>
    QualityCall Call { get; }

    /// <summary>See <see cref="QualityRepairRequest.Input"/>.</summary>
    RenderInput Input { get; }

    /// <summary>See <see cref="QualityRepairRequest.Style"/>.</summary>
    Styles.IVideoSettings? Style { get; }

    /// <summary>See <see cref="QualityRepairRequest.Scene"/>.</summary>
    int Scene { get; }

    /// <summary>See <see cref="QualityRepairRequest.Spans"/>.</summary>
    IReadOnlyList<SpeechSpan>? Spans { get; }

    /// <summary>See <see cref="QualityRepairRequest.ImagePrompt"/>.</summary>
    string ImagePrompt { get; }

    /// <summary>See <see cref="QualityRepairRequest.Findings"/>.</summary>
    IReadOnlyList<QualityFinding> Findings { get; }

    /// <summary>See <see cref="QualityRepairRequest.ContentKind"/>.</summary>
    string ContentKind { get; }

    /// <summary>See <see cref="QualityRepairRequest.TargetSeconds"/>.</summary>
    int TargetSeconds { get; }
}
