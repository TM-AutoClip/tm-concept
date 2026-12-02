namespace TMConcept.Desktop.Updates;

/// <summary>The read side of <see cref="GitHubRelease"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IGitHubRelease
{
    /// <summary>See <see cref="GitHubRelease.Tag"/>.</summary>
    string Tag { get; }

    /// <summary>See <see cref="GitHubRelease.Name"/>.</summary>
    string? Name { get; }

    /// <summary>See <see cref="GitHubRelease.Body"/>.</summary>
    string? Body { get; }

    /// <summary>See <see cref="GitHubRelease.Draft"/>.</summary>
    bool Draft { get; }

    /// <summary>See <see cref="GitHubRelease.Prerelease"/>.</summary>
    bool Prerelease { get; }

    /// <summary>See <see cref="GitHubRelease.Page"/>.</summary>
    string? Page { get; }

    /// <summary>See <see cref="GitHubRelease.PublishedAt"/>.</summary>
    DateTimeOffset? PublishedAt { get; }

    /// <summary>See <see cref="GitHubRelease.Assets"/>.</summary>
    List<GitHubAsset> Assets { get; }
}
