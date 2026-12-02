using Microsoft.Extensions.Logging;
using TMConcept.Core.Speech;

namespace TMConcept.Speech.Speech;

/// <summary>
/// A sherpa-onnx voice in the speech worker. Kokoro reads its English dictionary once, before its first scene, and speaks only the words it
/// knows (the count of the others is logged, never the words); Pocket TTS needs a voice sample. A voice that copies a voice reads its sample
/// here: only the numbers reach the native library, never the path.
/// </summary>
internal sealed class SherpaWorkerSession(ISherpaSynthesizer synthesizer, Core.Speech.IWaveFile waves) : WorkerSessionBase(waves)
{
    private IKokoroLexicon? _lexicon;

    /// <inheritdoc />
    public override SpeechWorkerReply Speak(SpeechWorkerRequest request, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(logger);
        if (synthesizer.IsKokoro && _lexicon is null)
        {
            _lexicon = KokoroLexicon.Load(SherpaSynthesizer.KokoroFiles[3]);
            logger.LogInformation("Kokoro dictionary read: {Words} words", _lexicon.Count);
        }

        IReadOnlyList<string> skipped = [];
        var text = _lexicon is null ? request.Text : _lexicon.Prepare(request.Text, out skipped);
        var (reference, referenceRate) = request.ReferenceWav is { Length: > 0 } wav ? Waves.ReadMonoPcm16(wav) : (null, 0);
        if (synthesizer.IsPocket && reference is not { Length: > 0 })
        {
            return Failed("Pocket TTS needs a voice sample.");
        }

        var (samples, rate) = synthesizer.Speak(text, request.Language, request.Speaker, request.Speed, request.Steps, reference, referenceRate);

        // An engine that could not turn the text into sounds returns no samples: that is a failure, never a silent clip.
        if (rate <= 0 || samples.Length == 0)
        {
            return Failed("The voice produced no audio for the text.");
        }

        return Written(request, samples, rate, skipped.Count > 0 ? skipped : null);
    }

    /// <inheritdoc />
    protected override void Release() => synthesizer.Dispose();
}
