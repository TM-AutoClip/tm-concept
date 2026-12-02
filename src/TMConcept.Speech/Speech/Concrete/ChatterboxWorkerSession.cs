using Microsoft.Extensions.Logging;
using TMConcept.Core.Speech;
using TMConcept.Speech.Chatterbox;

namespace TMConcept.Speech.Speech;

/// <summary>Chatterbox in the speech worker: it speaks only in the voice of the request's 24 kHz sample.</summary>
internal sealed class ChatterboxWorkerSession(IChatterboxSynthesizer chatterbox, Core.Speech.IWaveFile waves) : WorkerSessionBase(waves)
{
    /// <inheritdoc />
    public override SpeechWorkerReply Speak(SpeechWorkerRequest request, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(logger);
        if (request.ReferenceWav is not { Length: > 0 } wav)
        {
            return Failed("Chatterbox needs a voice sample.");
        }

        var (reference, rate) = Waves.ReadMonoPcm16(wav);
        if (rate != ChatterboxModel.SampleRate || reference.Length == 0)
        {
            return Failed("The voice sample is not a 24 kHz recording.");
        }

        var samples = chatterbox.Speak(request.Text, request.Language, reference);
        if (samples.Length == 0)
        {
            return Failed("The voice produced no audio for the text.");
        }

        var reply = Written(request, samples, ChatterboxModel.SampleRate);
        logger.LogInformation("Chatterbox: {Tokens} speech tokens; voice sample {Sample} ms, language model {Language} ms, decoder {Decoder} ms",
            chatterbox.LastTokens, chatterbox.LastTimes.Sample, chatterbox.LastTimes.Language, chatterbox.LastTimes.Decoder);
        return reply;
    }

    /// <inheritdoc />
    protected override void Release() => chatterbox.Dispose();
}
