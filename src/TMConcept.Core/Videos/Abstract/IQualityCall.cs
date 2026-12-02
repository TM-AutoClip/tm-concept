using TMConcept.Core.Models;

namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="QualityCall"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IQualityCall
{
    /// <summary>See <see cref="QualityCall.Model"/>.</summary>
    ResolvedModel Model { get; }

    /// <summary>See <see cref="QualityCall.Steps"/>.</summary>
    IVideoStepProgress Steps { get; }

    /// <summary>See <see cref="QualityCall.VideoId"/>.</summary>
    Guid VideoId { get; }
}
