namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="VideoRecord"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IVideoRecord
{
    /// <summary>Id.</summary>
    Guid Id { get; }

    /// <summary>Concept (null when the concept was deleted later).</summary>
    Guid? ConceptId { get; }

    /// <summary>Profile.</summary>
    Guid ProfileId { get; }

    /// <summary>Title copy.</summary>
    string Title { get; }

    /// <summary>Folder relative to the library folder.</summary>
    string Folder { get; }

    /// <summary>Video file name inside the folder.</summary>
    string FileName { get; }

    /// <summary>Thumbnail file name inside the folder.</summary>
    string ThumbnailName { get; }

    /// <summary>Duration in milliseconds.</summary>
    long DurationMs { get; }

    /// <summary>Width.</summary>
    int Width { get; }

    /// <summary>Height.</summary>
    int Height { get; }

    /// <summary>Frames per second.</summary>
    int Fps { get; }

    /// <summary>File size.</summary>
    long SizeBytes { get; }

    /// <summary>Engine code.</summary>
    string Engine { get; }

    /// <summary>Engine version.</summary>
    string EngineVersion { get; }

    /// <summary>Model that wrote the code.</summary>
    string CodeModel { get; }

    /// <summary>Model that wrote the concept.</summary>
    string ConceptModel { get; }

    /// <summary>Speech engine and voice (empty = silent).</summary>
    string SpeechModel { get; }

    /// <summary>Image model (empty = none).</summary>
    string ImageModel { get; }

    /// <summary>Production settings as JSON.</summary>
    string SettingsJson { get; }

    /// <summary>Version of the code prompt.</summary>
    string PromptVersion { get; }

    /// <summary>Total cost (USD).</summary>
    decimal TotalUsd { get; }

    /// <summary>Whether every part of the cost is exact.</summary>
    bool CostExact { get; }

    /// <summary>Production time in milliseconds.</summary>
    long ElapsedMs { get; }

    /// <summary>Warnings and labels shown in the details (one per line), e.g. "silent" or the non-commercial voice label.</summary>
    string Warnings { get; }

    /// <summary>Created (UTC).</summary>
    DateTimeOffset CreatedAtUtc { get; }

    /// <summary>The cover file relative to the library folder (plan 0.1.93); empty when there is none.</summary>
    string CoverPath { get; }

    /// <summary>Whether the video has a cover (plan 0.1.93).</summary>
    CoverState CoverState { get; }
}
