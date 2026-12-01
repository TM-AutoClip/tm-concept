using TMConcept.Core.DiskSpace;
using TMConcept.Core.Music;

namespace TMConcept.Desktop.DiskSpace;

/// <summary>
/// The storage row "Kullanılmayan müzikler" (0.1.76, plan L1): the Openverse tracks in <c>&lt;data&gt;/music</c> that no profile and no video
/// uses (<see cref="IMusicFileUsage"/>). The clean-up and the full delete take it. Removing it asks <see cref="IMusicFileUsage"/> again for
/// each file (a track chosen after the page was listed stays); "Müziklerim" is never in it.
/// </summary>
public sealed class UnusedMusicItem(string name, long bytes, IReadOnlyList<string> paths, IMusicFileUsage usage)
    : DiskItemBase(RowKey, name, DiskArea.Work, DiskItemState.Leftover, bytes, paths)
{
    /// <summary>The row's key.</summary>
    public const string RowKey = "data:music:unused";

    /// <inheritdoc />
    public override bool InCleanup => true;

    /// <inheritdoc />
    public override bool InFullDelete => true;

    /// <inheritdoc />
    public override async Task RemoveAsync(IFolderDiscard discard, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(discard);
        await usage.DeleteUnusedAsync(Paths, cancellationToken).ConfigureAwait(false);
        var left = Paths.Where(File.Exists).ToList();
        if (left.Count > 0 && (await usage.UnusedAsync(cancellationToken).ConfigureAwait(false)).Intersect(left, StringComparer.OrdinalIgnoreCase).Any())
        {
            throw new IOException("An unused track could not be deleted now (a player may hold it); it is tried again at the next start.");
        }
    }
}
