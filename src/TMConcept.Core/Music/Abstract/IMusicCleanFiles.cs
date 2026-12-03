namespace TMConcept.Core.Music;

/// <summary>
/// The sound files around a cleaner that works on plain samples (music 5): any piece Müziklerim holds (mp3, m4a, ogg, flac, wav…) read as a
/// 32-bit float WAV at its own rate and channels, the cleaned samples written as 24-bit FLAC, or a filter of ffmpeg's own run straight into
/// one. With the app's ffmpeg.
/// </summary>
public interface IMusicCleanFiles
{
    /// <summary>Writes <paramref name="input"/> as a 32-bit float WAV <paramref name="wav"/> (its rate and channels kept).</summary>
    Task DecodeAsync(string input, string wav, CancellationToken cancellationToken);

    /// <summary>Writes <paramref name="wav"/> as a 24-bit FLAC <paramref name="flac"/>.</summary>
    Task EncodeAsync(string wav, string flac, CancellationToken cancellationToken);

    /// <summary>Writes <paramref name="input"/> through the ffmpeg audio filter <paramref name="filter"/> as a 24-bit FLAC <paramref name="flac"/>.</summary>
    Task FilterAsync(string input, string filter, string flac, CancellationToken cancellationToken);
}
