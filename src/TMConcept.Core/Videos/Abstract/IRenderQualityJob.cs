using TMConcept.Core.Engines;
using TMConcept.Core.Models;
using TMConcept.Core.Speech;

namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="RenderQualityJob"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IRenderQualityJob
{
    /// <summary>See <see cref="RenderQualityJob.Reviewer"/>.</summary>
    ResolvedModel? Reviewer { get; }

    /// <summary>See <see cref="RenderQualityJob.CodeModel"/>.</summary>
    ResolvedModel CodeModel { get; }

    /// <summary>See <see cref="RenderQualityJob.Engine"/>.</summary>
    IVideoEngine Engine { get; }

    /// <summary>See <see cref="RenderQualityJob.Options"/>.</summary>
    VideoOptions Options { get; }

    /// <summary>See <see cref="RenderQualityJob.Render"/>.</summary>
    RenderOutcome Render { get; }

    /// <summary>See <see cref="RenderQualityJob.Work"/>.</summary>
    string Work { get; }

    /// <summary>See <see cref="RenderQualityJob.Spans"/>.</summary>
    IReadOnlyList<IReadOnlyList<SpeechSpan>?> Spans { get; }

    /// <summary>See <see cref="RenderQualityJob.ImagePrompts"/>.</summary>
    IReadOnlyList<string> ImagePrompts { get; }

    /// <summary>See <see cref="RenderQualityJob.Steps"/>.</summary>
    IVideoStepProgress Steps { get; }

    /// <summary>See <see cref="RenderQualityJob.VideoId"/>.</summary>
    Guid VideoId { get; }

    /// <summary>See <see cref="RenderQualityJob.Report"/>.</summary>
    QualityReport Report { get; }

    /// <summary>See <see cref="RenderQualityJob.ContentKind"/>.</summary>
    string ContentKind { get; }

    /// <summary>See <see cref="RenderQualityJob.TargetSeconds"/>.</summary>
    int TargetSeconds { get; }
}
