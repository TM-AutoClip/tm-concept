namespace TMConcept.Desktop.Updates;

/// <summary>What <see cref="ReleaseFeed"/> does for the rest of the app (code layout 4, 0.1.87: every class of the desktop app is bound to an interface of ours; its users take this contract).</summary>
public interface IReleaseFeed : IDisposable
{
    /// <summary>The last look (never null; empty before the first).</summary>
    UpdateCheckState State();

    /// <summary>The newest published release (by version), or null when none is known (<see cref="ReleasesAsync"/>).</summary>
    Task<GitHubRelease?> LatestAsync(CancellationToken cancellationToken);

    /// <summary>
    /// The published releases, newest version first: GitHub's answer (a conditional request; 304 = the kept list), or the kept list while
    /// GitHub asked to wait (a rate limit; logged, nothing shown). Empty when none is known. Network problems are logged and leave the kept
    /// list. Since 0.1.54 every look asks GitHub (the start and "Check now" alike).
    /// </summary>
    Task<IReadOnlyList<GitHubRelease>> ReleasesAsync(CancellationToken cancellationToken);
}
