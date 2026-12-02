using TMConcept.Core.DiskSpace;
using TMConcept.Core.Videos;

namespace TMConcept.Desktop.DiskSpace;

/// <summary>
/// A storage row of one older version of a made video (0.1.76, plan L4): its project, clips and music copy, which only a new version made from
/// it needs. Neither clean-up takes it (user data): only ticking it and "Yalnız videoyu tut" (or "Remove selected") does, after the page asked
/// with the size and "cannot be undone". Removing it trims the version through <see cref="IVersionTrimmer"/> (the video stays, the version is
/// marked video only).
/// </summary>
public sealed class VideoOnlyItem(string key, string name, long bytes, string versionFolder, IReadOnlyList<string> paths, IVersionTrimmer trimmer)
    : DiskItemBase(key, name, DiskArea.Library, DiskItemState.Leftover, bytes, paths)
{
    /// <summary>The start of every key of these rows (<see cref="IDiskSelection.VideoOnly"/>).</summary>
    public const string KeyPrefix = "library:video-only:";

    /// <summary>The version folder the row trims.</summary>
    public string VersionFolder { get; } = versionFolder;

    /// <inheritdoc />
    public override bool InCleanup => false;

    /// <inheritdoc />
    public override bool InFullDelete => false;

    /// <inheritdoc />
    public override async Task RemoveAsync(IFolderDiscard discard, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(discard);
        await trimmer.TrimAsync(VersionFolder, cancellationToken).ConfigureAwait(false);
    }
}
