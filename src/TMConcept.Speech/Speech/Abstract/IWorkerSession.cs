using Microsoft.Extensions.Logging;

namespace TMConcept.Speech.Speech;

/// <summary>A model loaded in the speech worker: it answers the requests until the worker ends (then it is disposed).</summary>
public interface IWorkerSession : IDisposable
{
    /// <summary>The vectors of <paramref name="texts"/>; a voice answers that it holds no embedding model.</summary>
    SpeechWorkerReply Embed(IReadOnlyList<string> texts);

    /// <summary>Speaks one scene into its output file; the embedding model answers that it holds no voice.</summary>
    SpeechWorkerReply Speak(SpeechWorkerRequest request, ILogger logger);
}
