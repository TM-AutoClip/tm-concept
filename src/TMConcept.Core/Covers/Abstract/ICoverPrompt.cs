namespace TMConcept.Core.Covers;

/// <summary>
/// The cover text call's prompt (plan 0.1.93): its stable part, its changing part (the video, and the first answer's problems for the
/// repair) and its output limit. One place for the writer (<see cref="CoverWriterBase"/>) and the cost estimate
/// (<see cref="Videos.CoverCostLine"/>), so the estimate counts what is sent.
/// </summary>
public interface ICoverPrompt
{
    /// <summary>The stable part of the prompt.</summary>
    string System { get; }

    /// <summary>The answer's output limit.</summary>
    int OutputTokens { get; }

    /// <summary>The changing part of the prompt: the video, and the problems of the first answer when this is the repair.</summary>
    string User(CoverBrief brief, IReadOnlyList<string> problems);
}
