using TMConcept.Core.Chat;
using TMConcept.Core.Music;

namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="VideoProgress"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IVideoProgress
{
    /// <summary>See <see cref="VideoProgress.Share"/>.</summary>
    double Share { get; }

    /// <summary>See <see cref="VideoProgress.Step"/>.</summary>
    VideoStepKind? Step { get; }

    /// <summary>See <see cref="VideoProgress.Detail"/>.</summary>
    string Detail { get; }

    /// <summary>See <see cref="VideoProgress.SpentUsd"/>.</summary>
    decimal SpentUsd { get; }

    /// <summary>See <see cref="VideoProgress.Plan"/>.</summary>
    IReadOnlyList<VideoStepKind> Plan { get; }

    /// <summary>See <see cref="VideoProgress.Done"/>.</summary>
    int Done { get; }

    /// <summary>See <see cref="VideoProgress.Total"/>.</summary>
    int Total { get; }

    /// <summary>See <see cref="VideoProgress.Call"/>.</summary>
    ChatProgress? Call { get; }

    /// <summary>See <see cref="VideoProgress.Music"/>.</summary>
    MusicProgress? Music { get; }
}
