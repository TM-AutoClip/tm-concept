namespace TMConcept.Core.Subtitles;

/// <summary>The read side of <see cref="TimedWord"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface ITimedWord
{
    /// <summary>See <see cref="TimedWord.Text"/>.</summary>
    string Text { get; }

    /// <summary>See <see cref="TimedWord.StartMs"/>.</summary>
    long StartMs { get; }

    /// <summary>See <see cref="TimedWord.EndMs"/>.</summary>
    long EndMs { get; }

    /// <summary>See <see cref="TimedWord.Interpolated"/>.</summary>
    bool Interpolated { get; }
}
