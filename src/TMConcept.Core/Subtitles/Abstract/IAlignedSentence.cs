namespace TMConcept.Core.Subtitles;

/// <summary>The read side of <see cref="AlignedSentence"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IAlignedSentence
{
    /// <summary>See <see cref="AlignedSentence.Text"/>.</summary>
    string Text { get; }

    /// <summary>See <see cref="AlignedSentence.Words"/>.</summary>
    IReadOnlyList<TimedWord> Words { get; }

    /// <summary>See <see cref="AlignedSentence.MatchRatio"/>.</summary>
    double MatchRatio { get; }

    /// <summary>Too little of it was heard: listen to it before publishing.</summary>
    bool NeedsListening { get; }
}
