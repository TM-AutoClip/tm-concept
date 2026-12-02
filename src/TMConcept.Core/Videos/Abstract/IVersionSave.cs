using TMConcept.Core.Profiles;
using TMConcept.Core.Render;
using TMConcept.Core.Speech;

namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="VersionSave"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IVersionSave
{
    /// <summary>See <see cref="VersionSave.Id"/>.</summary>
    Guid Id { get; }

    /// <summary>See <see cref="VersionSave.Profile"/>.</summary>
    Profile Profile { get; }

    /// <summary>See <see cref="VersionSave.ConceptId"/>.</summary>
    Guid? ConceptId { get; }

    /// <summary>See <see cref="VersionSave.Title"/>.</summary>
    string Title { get; }

    /// <summary>See <see cref="VersionSave.Work"/>.</summary>
    string Work { get; }

    /// <summary>See <see cref="VersionSave.Render"/>.</summary>
    RenderOutcome Render { get; }

    /// <summary>See <see cref="VersionSave.Clips"/>.</summary>
    IReadOnlyList<SpeechClip?> Clips { get; }

    /// <summary>See <see cref="VersionSave.Target"/>.</summary>
    VersionTarget Target { get; }

    /// <summary>See <see cref="VersionSave.TargetFolder"/>.</summary>
    string TargetFolder { get; }

    /// <summary>See <see cref="VersionSave.Options"/>.</summary>
    VideoOptions Options { get; }

    /// <summary>See <see cref="VersionSave.EngineName"/>.</summary>
    string EngineName { get; }

    /// <summary>See <see cref="VersionSave.CodeModel"/>.</summary>
    string CodeModel { get; }

    /// <summary>See <see cref="VersionSave.SpeechModel"/>.</summary>
    string SpeechModel { get; }

    /// <summary>See <see cref="VersionSave.ImageModel"/>.</summary>
    string ImageModel { get; }

    /// <summary>See <see cref="VersionSave.PromptVersion"/>.</summary>
    string PromptVersion { get; }

    /// <summary>See <see cref="VersionSave.Warnings"/>.</summary>
    IReadOnlyList<string> Warnings { get; }

    /// <summary>See <see cref="VersionSave.Spent"/>.</summary>
    IReadOnlyList<VideoCost> Spent { get; }

    /// <summary>See <see cref="VersionSave.ExtraCosts"/>.</summary>
    IReadOnlyList<VideoCost> ExtraCosts { get; }

    /// <summary>See <see cref="VersionSave.Watch"/>.</summary>
    System.Diagnostics.Stopwatch Watch { get; }

    /// <summary>The video's input with its real captions (subtitles, narration file and the kept <c>source/input.json</c> are made from it).</summary>
    RenderInput Input { get; }

    /// <summary>The edited scene texts with their markers (a new voice), kept as <see cref="VideoFolders.ScriptFile"/>; null = none.</summary>
    IReadOnlyList<string>? Script { get; }

    /// <summary>The background music checked when the run started (0.1.44, <see cref="VideoAssembler.PrepareMusicAsync"/>); null = none. It is mixed under the narration and copied into the version folder with its line in the asset record.</summary>
    PreparedMusic? Music { get; }

    /// <summary>What the template's quality mode found (F11 + F14, 0.1.50); null = it did not review (Fast, or no reviewer). Written into the version's <see cref="VideoFolders.Quality"/> folder with its sheets.</summary>
    QualityReport? Quality { get; }
}
