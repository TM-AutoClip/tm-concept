namespace TMConcept.Desktop.Updates;

/// <summary>The read side of <see cref="GitHubAsset"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IGitHubAsset
{
    /// <summary>See <see cref="GitHubAsset.Name"/>.</summary>
    string Name { get; }

    /// <summary>See <see cref="GitHubAsset.DownloadUrl"/>.</summary>
    string DownloadUrl { get; }

    /// <summary>See <see cref="GitHubAsset.Size"/>.</summary>
    long Size { get; }

    /// <summary>See <see cref="GitHubAsset.Digest"/>.</summary>
    string? Digest { get; }
}
