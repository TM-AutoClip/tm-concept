namespace TMConcept.Core.Videos;

/// <summary>
/// The asset record of a version folder (<see cref="VideoFolders.AssetsFile"/>): which outside files the video uses, with their source, licence
/// and attribution (code layout 2: was the static <c>AssetLedger</c>; it reads and writes files, so it is a service from DI).
/// </summary>
public interface IAssetLedger
{
    /// <summary>Writes the record into <paramref name="versionFolder"/> (an empty list when the video uses nothing from outside).</summary>
    Task WriteAsync(string versionFolder, IReadOnlyList<AssetEntry> entries, CancellationToken cancellationToken);

    /// <summary>The record of a version folder; empty when it has none or it cannot be read (a warning in the log says why).</summary>
    Task<IReadOnlyList<AssetEntry>> ReadAsync(string versionFolder, CancellationToken cancellationToken);

    /// <summary>The entry asks for credit: a Creative Commons Attribution licence, or an attribution text the user wrote for their own file.</summary>
    bool NeedsAttribution(AssetEntry entry);

    /// <summary>The credit lines for the video's description, one per entry that asks for it; empty when none asks.</summary>
    string AttributionText(IEnumerable<AssetEntry> entries);
}
