using TMConcept.Core.Profiles;
using TMConcept.Core.Speech;

namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="RevoiceJob"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IRevoiceJob
{
    /// <summary>See <see cref="RevoiceJob.Source"/>.</summary>
    VersionSource Source { get; }

    /// <summary>See <see cref="RevoiceJob.Profile"/>.</summary>
    Profile Profile { get; }

    /// <summary>See <see cref="RevoiceJob.SceneTexts"/>.</summary>
    IReadOnlyList<string> SceneTexts { get; }

    /// <summary>See <see cref="RevoiceJob.Voice"/>.</summary>
    SpeechSetup? Voice { get; }
}
