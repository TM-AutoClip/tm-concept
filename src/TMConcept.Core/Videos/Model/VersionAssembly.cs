using TMConcept.Core.Subtitles;

namespace TMConcept.Core.Videos;

/// <summary>
/// What the assembly steps of a version folder share (<see cref="IAssemblyStep"/>; 0.1.88, big classes 3): made by the version saver after
/// the mux, filled by the steps in their order.
/// </summary>
public sealed class VersionAssembly : IVersionAssembly
{
    /// <inheritdoc />
    public required VersionSave Save { get; init; }

    /// <inheritdoc />
    public required IVideoStepProgress Steps { get; init; }

    /// <inheritdoc />
    public required string Folder { get; init; }

    /// <inheritdoc />
    public required string Muxed { get; init; }

    /// <inheritdoc />
    public required string Output { get; init; }

    /// <inheritdoc />
    public required SubtitleTimingResult Timing { get; init; }

    /// <inheritdoc />
    public required IReadOnlyList<SubtitleSource> SceneTexts { get; init; }

    /// <summary>The warning codes the steps found (the motion check's), in their order.</summary>
    public List<string> Warnings { get; } = [];

    /// <inheritdoc />
    public bool Thumbnail { get; set; }
}
