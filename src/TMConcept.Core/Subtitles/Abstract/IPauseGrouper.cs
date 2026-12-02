using System.Text;

namespace TMConcept.Core.Subtitles;

/// <summary>The contract of <see cref="PauseGrouper"/> (code layout 3, 0.1.86: was a static class; now a service of the app's container).</summary>
public interface IPauseGrouper
{
    /// <summary>
    /// The cues of <paramref name="words"/> (in order; <paramref name="language"/> chooses the conjunctions), each at most two lines of
    /// <paramref name="lineLength"/> characters, each carrying its words' times (<see cref="SubtitleCue.Words"/>). No cue ends after
    /// <paramref name="endMs"/> or starts before <paramref name="startMs"/>.
    /// </summary>
    IReadOnlyList<SubtitleCue> Group(IReadOnlyList<TimedWord> words, string language, int lineLength, long startMs, long endMs);

    /// <summary>
    /// Words that start a new clause (in the form of <see cref="AlignmentText.Fold"/>; the narration's language decides which list): a group
    /// breaks before them once it is long enough. Only the two languages of the app's interface for now; any other language breaks without
    /// them.
    /// </summary>
    IReadOnlySet<string> Conjunctions(string language);
}
