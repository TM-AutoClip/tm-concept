using TMConcept.Core.Models;
using TMConcept.Core.Profiles;
using TMConcept.Core.Speech;

namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="FixJob"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IFixJob
{
    /// <summary>See <see cref="FixJob.Source"/>.</summary>
    VersionSource Source { get; }

    /// <summary>See <see cref="FixJob.Profile"/>.</summary>
    Profile Profile { get; }

    /// <summary>See <see cref="FixJob.Notes"/>.</summary>
    IReadOnlyList<SceneNote> Notes { get; }

    /// <summary>See <see cref="FixJob.CodeModel"/>.</summary>
    ResolvedModel CodeModel { get; }

    /// <summary>See <see cref="FixJob.Voice"/>.</summary>
    SpeechSetup? Voice { get; }

    /// <summary>See <see cref="FixJob.ImageModel"/>.</summary>
    ResolvedModel? ImageModel { get; }
}
