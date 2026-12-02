namespace TMConcept.Core.Subtitles;

/// <summary>The read side of <see cref="SubtitleSource"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface ISubtitleSource
{
    /// <summary>See <see cref="SubtitleSource.StartMs"/>.</summary>
    long StartMs { get; }

    /// <summary>See <see cref="SubtitleSource.DurationMs"/>.</summary>
    long DurationMs { get; }

    /// <summary>See <see cref="SubtitleSource.Text"/>.</summary>
    string Text { get; }
}
