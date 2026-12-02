namespace TMConcept.Desktop.Updates;

/// <summary>The contract of <see cref="BundledReleaseNotes"/>: the release notes built into the app.</summary>
public interface IBundledReleaseNotes
{
    /// <summary>Every embedded version with its notes, newest first.</summary>
    IReadOnlyList<VersionNotes> All { get; }

    /// <summary>The notes of <paramref name="version"/>; null when none is embedded.</summary>
    VersionNotes? Of(AppVersion version);
}
