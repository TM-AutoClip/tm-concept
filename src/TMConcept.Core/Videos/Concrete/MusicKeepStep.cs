namespace TMConcept.Core.Videos;

/// <summary>
/// The music copy and asset record of a version (F15; a version folder step, 0.1.88): the track into <see cref="VideoFolders.Music"/>,
/// every outside file's line into <see cref="VideoFolders.AssetsFile"/> (an empty list without music).
/// </summary>
public sealed class MusicKeepStep(IAssetLedger ledger) : IAssemblyStep
{
    /// <inheritdoc />
    public async Task RunAsync(VersionAssembly assembly, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        var music = assembly.Save.Music;
        var entries = new List<AssetEntry>();
        if (music is not null)
        {
            var target = Path.Combine(assembly.Folder, VideoFolders.Music);
            Directory.CreateDirectory(target);
            File.Copy(music.File, Path.Combine(target, music.Entry.File), overwrite: true);
            entries.Add(music.Entry);
        }

        await ledger.WriteAsync(assembly.Folder, entries, cancellationToken).ConfigureAwait(false);
    }
}
