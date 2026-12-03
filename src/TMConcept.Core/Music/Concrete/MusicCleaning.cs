using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using TMConcept.Core.DiskSpace;
using TMConcept.Core.Paths;

namespace TMConcept.Core.Music;

/// <inheritdoc cref="IMusicCleaning" />
/// <remarks>
/// Each run has its own folder under <c>&lt;work&gt;/music-clean</c> (<see cref="MusicGenerationRules.CleanWorkFolder"/>), removed for good
/// when the run ends however it ends (a program's intermediate files; developer, 1 Dec 2026). A folder a closed or killed app left (a float
/// copy of the piece, hundreds of MB for a long one) or one the remover could not delete is removed by the start-up sweep
/// (<see cref="ILeftoverSweep.CleanTemps"/>; review of music 5), which never touches the <see cref="ActiveFolders"/>. The cleaned copy is
/// moved into Müziklerim as a new piece that names its original and its cleaner (<see cref="IMyMusic.AddCleanedAsync"/>).
/// </remarks>
public sealed class MusicCleaning(IEnumerable<IMusicCleaner> cleaners, IMyMusic myMusic, IAppPaths paths, IWorkFolderRemover remover,
    ILogger<MusicCleaning> logger) : IMusicCleaning
{
    private readonly ConcurrentDictionary<string, byte> _active = new(StringComparer.OrdinalIgnoreCase);

    /// <inheritdoc />
    public IReadOnlyList<IMusicCleaner> Cleaners { get; } = [.. cleaners];

    /// <inheritdoc />
    public IReadOnlyCollection<string> ActiveFolders => [.. _active.Keys];

    /// <inheritdoc />
    public async Task<MyMusicEntry> CleanAsync(MyMusicEntry piece, IMusicCleaner cleaner, string title, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(piece);
        ArgumentNullException.ThrowIfNull(cleaner);
        ArgumentNullException.ThrowIfNull(title);
        if (!cleaner.Ready)
        {
            throw new MusicGenerationException("The sound cleaner is not installed: " + cleaner.Key) { Code = MusicFailure.Missing };
        }

        var work = Path.Combine(paths.WorkDirectory, MusicGenerationRules.CleanWorkFolder, Guid.NewGuid().ToString("N"));
        _active[work] = 0;
        try
        {
            var output = Path.Combine(work, MusicGenerationRules.CleanedName);
            logger.LogInformation("My music: cleaning {Name} with {Cleaner}", piece.Track.Title, cleaner.Key);
            await cleaner.CleanAsync(piece.Track.File, output, work, cancellationToken).ConfigureAwait(false);
            return await myMusic.AddCleanedAsync(new CleanedPiece(output, piece, cleaner.Key, title), cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            // The remover tries again a few times and logs what stays (the start-up sweep removes it later, ILeftoverSweep.CleanTemps).
            await remover.RemoveAsync(work, CancellationToken.None).ConfigureAwait(false);
            _active.TryRemove(work, out _);
        }
    }
}
