using Microsoft.Extensions.Logging;

namespace TMConcept.Speech.Speech;

/// <summary>
/// What the models of the speech worker share: a voice answers an embedding request with a refusal (only the embedding model embeds), and
/// the loaded model is released once when the worker ends.
/// </summary>
internal abstract class WorkerSessionBase(Core.Speech.IWaveFile waves) : IWorkerSession
{
    /// <summary>The WAV reader and writer (0.1.88: was the static WaveFile).</summary>
    protected Core.Speech.IWaveFile Waves => waves;

    private int _released;

    /// <inheritdoc />
    public virtual SpeechWorkerReply Embed(IReadOnlyList<string> texts) =>
        new(false, 0, "engine", "This worker holds a voice, not the embedding model.");

    /// <inheritdoc />
    public abstract SpeechWorkerReply Speak(SpeechWorkerRequest request, ILogger logger);

    /// <inheritdoc />
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _released, 1) == 0)
        {
            Release();
        }

        GC.SuppressFinalize(this);
    }

    /// <summary>Releases the loaded model (its native memory).</summary>
    protected abstract void Release();

    /// <summary>A failed scene with <paramref name="error"/> (code "engine").</summary>
    protected static SpeechWorkerReply Failed(string error) => new(false, 0, "engine", error);

    /// <summary>The scene spoken: <paramref name="samples"/> at <paramref name="rate"/> in the request's output file.</summary>
    protected SpeechWorkerReply Written(SpeechWorkerRequest request, float[] samples, int rate, IReadOnlyList<string>? skipped = null)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(samples);
        waves.WritePcm16(request.OutputWav, samples, rate);
        return new SpeechWorkerReply(true, (long)Math.Round(samples.Length * 1000.0 / rate), string.Empty, string.Empty, Skipped: skipped);
    }
}
