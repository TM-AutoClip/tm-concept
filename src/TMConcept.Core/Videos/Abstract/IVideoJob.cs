using TMConcept.Core.Concepts;
using TMConcept.Core.Models;
using TMConcept.Core.Profiles;

namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="VideoJob"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IVideoJob
{
    /// <summary>See <see cref="VideoJob.Concept"/>.</summary>
    Concept Concept { get; }

    /// <summary>See <see cref="VideoJob.Profile"/>.</summary>
    Profile Profile { get; }

    /// <summary>See <see cref="VideoJob.Options"/>.</summary>
    VideoOptions Options { get; }

    /// <summary>See <see cref="VideoJob.CodeModel"/>.</summary>
    ResolvedModel CodeModel { get; }

    /// <summary>Who approves a previewed plan (the video page); null = the plan is never shown.</summary>
    IPlanReview? Review { get; }
}
