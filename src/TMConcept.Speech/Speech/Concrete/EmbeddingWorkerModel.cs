using System.Diagnostics;
using Microsoft.Extensions.Logging;
using TMConcept.Speech.Embeddings;

namespace TMConcept.Speech.Speech;

/// <summary>The local embedding model of the semantic duplicate check (ONNX Runtime), asked first.</summary>
internal sealed class EmbeddingWorkerModel(Core.Speech.IWaveFile waves) : IWorkerModel
{
    /// <inheritdoc />
    public int Order => 0;

    /// <inheritdoc />
    public bool IsHere() => File.Exists(LocalEmbeddingModels.TokenizerFile) && File.Exists(LocalEmbeddingModels.ModelFile);

    /// <inheritdoc />
    public IWorkerSession Load(string libraryFolder, int threads, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        var loading = Stopwatch.StartNew();
        var embedder = new OnnxEmbedder(libraryFolder, threads);
        logger.LogInformation("Embedding model loaded in {Ms} ms (ONNX Runtime {Version})", loading.ElapsedMilliseconds, embedder.RuntimeVersion);
        return new EmbeddingWorkerSession(embedder, waves);
    }
}
