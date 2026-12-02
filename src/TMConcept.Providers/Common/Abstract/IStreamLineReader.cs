namespace TMConcept.Providers.Common;

/// <summary>Reads a provider's streamed answer one line at a time (server-sent events or JSON lines) and keeps its text so far.</summary>
public interface IStreamLineReader
{
    /// <summary>The answer's text read so far.</summary>
    string Text { get; }

    /// <summary>Reads one line of the stream (an empty or unreadable line is skipped).</summary>
    void Add(string line);
}
