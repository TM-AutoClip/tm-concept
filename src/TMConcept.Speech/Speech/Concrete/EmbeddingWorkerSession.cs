using Microsoft.Extensions.Logging;
using TMConcept.Speech.Embeddings;

namespace TMConcept.Speech.Speech;

/// <summary>The local embedding model in the speech worker: it embeds texts and speaks nothing.</summary>
internal sealed class EmbeddingWorkerSession(IOnnxEmbedder embedder, Core.Speech.IWaveFile waves) : WorkerSessionBase(waves)
{
    /// <inheritdoc />
    public override SpeechWorkerReply Embed(IReadOnlyList<string> texts) => new(true, 0, string.Empty, string.Empty, embedder.Embed(texts));

    /// <inheritdoc />
    public override SpeechWorkerReply Speak(SpeechWorkerRequest request, ILogger logger) =>
        new(false, 0, "engine", "This worker holds the embedding model, not a voice.");

    /// <inheritdoc />
    protected override void Release() => embedder.Dispose();
}
