namespace TMConcept.Core.Subtitles;

/// <summary>The contract of <see cref="WordAligner"/> (code layout 3, 0.1.86: was a static class; now a service of the app's container).</summary>
public interface IWordAligner
{
    /// <summary>
    /// The sentences of <paramref name="text"/> with their words placed between <paramref name="fromMs"/> and <paramref name="toMs"/> on the
    /// times of <paramref name="heard"/> (already limited to that part, in the same time base). Null when the part is too long to compare
    /// (<see cref="MaxCells"/>). A text without words gives no sentence.
    /// </summary>
    IReadOnlyList<AlignedSentence>? Align(string text, IReadOnlyList<RecognizedWord> heard, long fromMs, long toMs);
}
