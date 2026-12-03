using TMConcept.Core.Models;
using TMConcept.Core.Render;
using TMConcept.Core.Speech;

namespace TMConcept.Core.Plans;

/// <summary>The read side of <see cref="PlanRequest"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IPlanRequest
{
    /// <summary>See <see cref="PlanRequest.CodeModel"/>.</summary>
    ResolvedModel CodeModel { get; }

    /// <summary>See <see cref="PlanRequest.PointsModel"/>.</summary>
    ResolvedModel? PointsModel { get; }

    /// <summary>See <see cref="PlanRequest.Input"/>.</summary>
    RenderInput Input { get; }

    /// <summary>See <see cref="PlanRequest.Style"/>.</summary>
    Styles.IVideoSettings? Style { get; }

    /// <summary>See <see cref="PlanRequest.Spans"/>.</summary>
    IReadOnlyList<IReadOnlyList<SpeechSpan>?> Spans { get; }

    /// <summary>See <see cref="PlanRequest.ImagePrompts"/>.</summary>
    IReadOnlyList<string> ImagePrompts { get; }

    /// <summary>See <see cref="PlanRequest.ProjectFolder"/>.</summary>
    string ProjectFolder { get; }

    /// <summary>See <see cref="PlanRequest.VideoId"/>.</summary>
    Guid VideoId { get; }

    /// <summary>See <see cref="PlanRequest.Subtitles"/>.</summary>
    bool Subtitles { get; }

    /// <summary>See <see cref="PlanRequest.MusicHints"/>.</summary>
    bool MusicHints { get; }

    /// <summary>See <see cref="PlanRequest.Notes"/>.</summary>
    IReadOnlyList<Videos.SceneNote>? Notes { get; }

    /// <summary>See <see cref="PlanRequest.Previous"/>.</summary>
    string Previous { get; }

    /// <summary>See <see cref="PlanRequest.ContentKind"/>.</summary>
    string ContentKind { get; }

    /// <summary>See <see cref="PlanRequest.TargetSeconds"/>.</summary>
    int TargetSeconds { get; }

    /// <summary>See <see cref="PlanRequest.MusicGuide"/>.</summary>
    Music.IMusicGuide? MusicGuide { get; }
}
