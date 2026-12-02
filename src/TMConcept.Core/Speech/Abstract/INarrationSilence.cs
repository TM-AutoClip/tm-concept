using System.Buffers.Binary;

namespace TMConcept.Core.Speech;

/// <summary>The contract of <see cref="NarrationSilence"/> (code layout 3, 0.1.86: was a static class; now a service of the app's container).</summary>
public interface INarrationSilence
{
    /// <summary>
    /// Trims <paramref name="path"/> in place. Returns the new length in milliseconds, or <c>null</c> when the format is not one this reads (the
    /// file is unchanged then). A clip that is silence only keeps one <see cref="NarrationGaps.MaxPauseMs"/> of it. The file is always written
    /// again: its edges fade in and out even when nothing is cut.
    /// </summary>
    long? Trim(string path);

    /// <summary>The longest silence anywhere in the clip, in milliseconds (0 for an unknown format): what a listener hears as a gap.</summary>
    long LongestGapMs(string path);

    /// <summary>
    /// The silences of a clip in milliseconds, in order: the one before the first word first, the one after the last word last (each 0 when
    /// there is none). Empty for an unknown format.
    /// </summary>
    IReadOnlyList<long> Gaps(string path);

    /// <summary>
    /// The spoken parts of a clip in milliseconds (every run of windows louder than <see cref="NarrationGaps.SilenceLevel"/>), in order; the
    /// background music ducks under them (0.1.44, <see cref="Media.MusicEnvelope"/>). <c>null</c> for a format this does not read; empty for
    /// a clip that is silence only.
    /// </summary>
    IReadOnlyList<Media.NarrationSpan>? Spoken(string path);
}
