namespace TMConcept.Desktop.Updates;

/// <summary>The read side of <see cref="UpdateCheckState"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IUpdateCheckState
{
    /// <summary>See <see cref="UpdateCheckState.CheckedAtUtc"/>.</summary>
    DateTimeOffset? CheckedAtUtc { get; }

    /// <summary>See <see cref="UpdateCheckState.ETag"/>.</summary>
    string? ETag { get; }

    /// <summary>See <see cref="UpdateCheckState.Releases"/>.</summary>
    List<GitHubRelease>? Releases { get; }

    /// <summary>See <see cref="UpdateCheckState.NotBeforeUtc"/>.</summary>
    DateTimeOffset? NotBeforeUtc { get; }
}
