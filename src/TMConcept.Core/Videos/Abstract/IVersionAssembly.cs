using TMConcept.Core.Subtitles;

namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="VersionAssembly"/>: what the assembly steps of a version folder share (0.1.88, big classes 3).</summary>
public interface IVersionAssembly
{
    /// <summary>What the run saves.</summary>
    VersionSave Save { get; }

    /// <summary>The run's progress.</summary>
    IVideoStepProgress Steps { get; }

    /// <summary>The version folder.</summary>
    string Folder { get; }

    /// <summary>The muxed video in the work folder (moved into the version folder by its step).</summary>
    string Muxed { get; }

    /// <summary>The finished video in the version folder.</summary>
    string Output { get; }

    /// <summary>The subtitles' cues and the sentences to listen to.</summary>
    SubtitleTimingResult Timing { get; }

    /// <summary>One source per scene (its start, its clip's length, its caption) for the narration text.</summary>
    IReadOnlyList<SubtitleSource> SceneTexts { get; }

    /// <summary>Whether a thumbnail was written.</summary>
    bool Thumbnail { get; }
}
