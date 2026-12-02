using TMConcept.Core.Engines;
using TMConcept.Core.Models;
using TMConcept.Core.Profiles;

namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="RecodeJob"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IRecodeJob
{
    /// <summary>See <see cref="RecodeJob.Source"/>.</summary>
    VersionSource Source { get; }

    /// <summary>See <see cref="RecodeJob.Profile"/>.</summary>
    Profile Profile { get; }

    /// <summary>See <see cref="RecodeJob.Engine"/>.</summary>
    IVideoEngine Engine { get; }

    /// <summary>See <see cref="RecodeJob.CodeModel"/>.</summary>
    ResolvedModel CodeModel { get; }
}
