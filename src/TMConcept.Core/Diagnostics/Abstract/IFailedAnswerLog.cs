namespace TMConcept.Core.Diagnostics;

/// <summary>
/// Keeps the model answers that could not be read (G8), masked, so a "the answer could not be read" error can be looked into: the log line
/// says that it happened, this keeps what came. Local only: the files go nowhere but into the "Report a problem" zip the user makes.
/// </summary>
public interface IFailedAnswerLog
{
    /// <summary>
    /// Keeps <paramref name="answer"/> of the work <paramref name="what"/> ("Scene plan", "Topic suggestions"); never throws (a file that
    /// cannot be written is a warning in the log). The oldest kept answers past the limits go for good.
    /// </summary>
    void Keep(string what, string answer);

    /// <summary>The kept answers' files that are still within the limits, oldest first.</summary>
    IReadOnlyList<string> Files();
}
