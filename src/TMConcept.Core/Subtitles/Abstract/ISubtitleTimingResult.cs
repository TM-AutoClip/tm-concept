namespace TMConcept.Core.Subtitles;

/// <summary>The read side of <see cref="SubtitleTimingResult"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface ISubtitleTimingResult
{
    /// <summary>See <see cref="SubtitleTimingResult.Cues"/>.</summary>
    IReadOnlyList<SubtitleCue> Cues { get; }

    /// <summary>See <see cref="SubtitleTimingResult.Sentences"/>.</summary>
    IReadOnlyList<AlignedSentence> Sentences { get; }

    /// <summary>See <see cref="SubtitleTimingResult.Warnings"/>.</summary>
    IReadOnlyList<string> Warnings { get; }

    /// <summary>Whether the words' times came from the voice (recognised or given by the voice engine).</summary>
    bool Heard { get; }
}
