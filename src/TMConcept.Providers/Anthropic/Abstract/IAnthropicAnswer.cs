using TMConcept.Core.Chat;

namespace TMConcept.Providers.Anthropic;

/// <summary>A whole Messages answer as read from a stream or a plain body: its text, why it stopped, what it cost and its error.</summary>
public interface IAnthropicAnswer
{
    /// <summary>The answer's text.</summary>
    string Text { get; }

    /// <summary>Why the model stopped.</summary>
    string StopReason { get; }

    /// <summary>The tokens used.</summary>
    ChatUsage Usage { get; }

    /// <summary>The error event of the stream, when there was one.</summary>
    (string Type, string Raw)? Error { get; }

    /// <summary>Whether the answer came as a stream.</summary>
    bool Streamed { get; }

    /// <summary>Stream lines that could not be read.</summary>
    int SkippedEvents { get; }
}
