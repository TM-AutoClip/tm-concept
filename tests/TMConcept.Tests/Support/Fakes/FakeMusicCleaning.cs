using TMConcept.Core.Music;

namespace TMConcept.Tests.Fakes;

/// <summary>"Sesi temizle" with no cleaner whose cleanings in <paramref name="active"/> run now (the start-up sweep's tests); it never cleans.</summary>
internal sealed class FakeMusicCleaning(IReadOnlyCollection<string> active) : IMusicCleaning
{
    /// <inheritdoc />
    public IReadOnlyList<IMusicCleaner> Cleaners { get; } = [];

    /// <inheritdoc />
    public IReadOnlyCollection<string> ActiveFolders { get; } = active;

    /// <inheritdoc />
    public Task<MyMusicEntry> CleanAsync(MyMusicEntry piece, IMusicCleaner cleaner, string title, CancellationToken cancellationToken) =>
        throw new NotSupportedException("The sweep's tests never clean a piece.");
}
