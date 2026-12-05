using TMConcept.Core.Chat;

namespace TMConcept.Providers.Google;

/// <summary>A whole Gemini answer as read from a stream or a plain body: its text, why it stopped, what it cost and its error.</summary>
public interface IGeminiAnswer
{
    /// <summary>The visible text (thought parts left out).</summary>
    string Text { get; }

    /// <summary>The first candidate's <c>finishReason</c> (<c>STOP</c>, <c>MAX_TOKENS</c>, <c>SAFETY</c>…; empty when none came).</summary>
    string FinishReason { get; }

    /// <summary><c>promptFeedback.blockReason</c>: the prompt itself was blocked (empty when it was not).</summary>
    string BlockReason { get; }

    /// <summary>The tokens used (thinking counted as output: it is billed as output).</summary>
    ChatUsage Usage { get; }

    /// <summary>The error object of the answer (its HTTP status and the raw object), when there was one.</summary>
    (int Status, string Raw)? Error { get; }

    /// <summary>Whether the answer came as a stream.</summary>
    bool Streamed { get; }

    /// <summary>Stream lines that could not be read.</summary>
    int SkippedEvents { get; }
}
