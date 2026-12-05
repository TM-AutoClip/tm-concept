using TMConcept.Core.Videos;

namespace TMConcept.Tests.Storage;

/// <summary>A row of <c>videos</c> as 0.1.17 stored it (no value converters, none of the columns added since, such as the cover of 0.1.93).</summary>
internal sealed class OldVideoRow
{
    public string Id { get; set; } = string.Empty;

    public string? ConceptId { get; set; }

    public string ProfileId { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Folder { get; set; } = string.Empty;

    public string FileName { get; set; } = string.Empty;

    public string ThumbnailName { get; set; } = string.Empty;

    public long DurationMs { get; set; }

    public int Width { get; set; }

    public int Height { get; set; }

    public int Fps { get; set; }

    public long SizeBytes { get; set; }

    public string Engine { get; set; } = string.Empty;

    public string EngineVersion { get; set; } = string.Empty;

    public string CodeModel { get; set; } = string.Empty;

    public string ConceptModel { get; set; } = string.Empty;

    public string SpeechModel { get; set; } = string.Empty;

    public string ImageModel { get; set; } = string.Empty;

    public string SettingsJson { get; set; } = string.Empty;

    public string PromptVersion { get; set; } = string.Empty;

    public string TotalUsd { get; set; } = "0.0";

    public long CostExact { get; set; }

    public long ElapsedMs { get; set; }

    public string Warnings { get; set; } = string.Empty;

    public long CreatedAtUtc { get; set; }

    /// <summary>The row of <paramref name="video"/>.</summary>
    public static OldVideoRow Of(VideoRecord video) => new()
    {
        Id = video.Id.ToString("D").ToUpperInvariant(),
        ConceptId = video.ConceptId?.ToString("D").ToUpperInvariant(),
        ProfileId = video.ProfileId.ToString("D").ToUpperInvariant(),
        Title = video.Title,
        Folder = video.Folder,
        FileName = video.FileName,
        CreatedAtUtc = video.CreatedAtUtc.UtcTicks,
    };
}
