using TMConcept.Core.Frames;
using TMConcept.Core.Models;
using TMConcept.Core.Videos;

namespace TMConcept.Core.Covers;

/// <summary>The read side of <see cref="CoverJob"/> (code layout: every record is bound to a contract of its own).</summary>
public interface ICoverJob
{
    /// <summary>See <see cref="CoverJob.Brief"/>.</summary>
    CoverBrief Brief { get; }

    /// <summary>See <see cref="CoverJob.TextModel"/>.</summary>
    ResolvedModel TextModel { get; }

    /// <summary>See <see cref="CoverJob.ImageModel"/>.</summary>
    ResolvedModel ImageModel { get; }

    /// <summary>See <see cref="CoverJob.Folder"/>.</summary>
    string Folder { get; }

    /// <summary>See <see cref="CoverJob.Shape"/>.</summary>
    IFrameShape Shape { get; }

    /// <summary>See <see cref="CoverJob.Steps"/>.</summary>
    IVideoStepProgress Steps { get; }
}
