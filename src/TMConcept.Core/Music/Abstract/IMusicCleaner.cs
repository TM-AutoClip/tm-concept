namespace TMConcept.Core.Music;

/// <summary>
/// One way to clean a piece's sound ("Sesi temizle" in Müziklerim, music 5, 3 Dec 2026): its own class per cleaner (DI), so a new cleaner is
/// a new class and the page and the flow (<see cref="IMusicCleaning"/>) stay as they are. It writes a cleaned copy and never touches the piece.
/// </summary>
public interface IMusicCleaner
{
    /// <summary>The cleaner's key, kept with the cleaned copy ("ffmpeg-afftdn").</summary>
    string Key { get; }

    /// <summary>The text key of its name on screen.</summary>
    string NameKey { get; }

    /// <summary>The components it needs, installed only after the user agreed (one confirmation listing their downloads).</summary>
    IReadOnlyList<string> Components { get; }

    /// <summary>Whether it is installed on this computer.</summary>
    bool Ready { get; }

    /// <summary>
    /// Writes the cleaned copy of <paramref name="input"/> to <paramref name="output"/> (24-bit FLAC), using <paramref name="work"/> for its
    /// intermediate files. A failure throws <see cref="MusicGenerationException"/>.
    /// </summary>
    Task CleanAsync(string input, string output, string work, CancellationToken cancellationToken);
}
