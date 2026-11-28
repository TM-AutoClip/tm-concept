using TMConcept.Core.Videos;

namespace TMConcept.Core.Music;

/// <summary>
/// Copies a music file into a run's work folder and reads its length (0.1.44; a service of its own since S2, 28 Nov 2026, shared by the music
/// sources and the music step). A missing, unreadable, damaged or silent file stops the video with <c>music</c>.
/// </summary>
public interface IMusicFileCopier
{
    /// <summary>Copies <paramref name="from"/> with its asset record line; <paramref name="origin"/> says in the log where it came from.</summary>
    Task<PreparedMusic> CopyAsync(string? from, AssetEntry entry, string origin, string work, CancellationToken cancellationToken);
}
