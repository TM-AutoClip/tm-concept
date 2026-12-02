namespace TMConcept.Core.Subtitles;

/// <summary>The read side of <see cref="SubtitleCue"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface ISubtitleCue
{
    /// <summary>See <see cref="SubtitleCue.StartMs"/>.</summary>
    long StartMs { get; }

    /// <summary>See <see cref="SubtitleCue.EndMs"/>.</summary>
    long EndMs { get; }

    /// <summary>See <see cref="SubtitleCue.Lines"/>.</summary>
    IReadOnlyList<string> Lines { get; }

    /// <summary>The words of <see cref="Lines"/> with their real times (empty: estimated by length).</summary>
    IReadOnlyList<TimedWord> Words { get; }
}
