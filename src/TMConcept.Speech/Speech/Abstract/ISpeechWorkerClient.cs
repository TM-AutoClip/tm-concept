namespace TMConcept.Speech.Speech;

/// <summary>Talks to the speech worker (the app's own program started again for the local voices and the embedding model).</summary>
public interface ISpeechWorkerClient : IDisposable
{
    /// <summary>Whether a worker runs.</summary>
    bool Running { get; }

    /// <summary>Speaks one scene with the voice of <paramref name="modelFolder"/>.</summary>
    Task<SpeechWorkerReply> SpeakAsync(string libraryFolder, string modelFolder, int threads, SpeechWorkerRequest request, CancellationToken cancellationToken);

    /// <summary>Turns <paramref name="texts"/> into vectors with the embedding model of <paramref name="modelFolder"/>.</summary>
    Task<IReadOnlyList<float[]>> EmbedAsync(string libraryFolder, string modelFolder, int threads, IReadOnlyList<string> texts, CancellationToken cancellationToken);

    /// <summary>Stops the worker when it was idle long enough.</summary>
    bool StopIfIdle();
}
