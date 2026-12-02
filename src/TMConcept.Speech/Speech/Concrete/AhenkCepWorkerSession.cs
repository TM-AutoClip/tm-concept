using Microsoft.Extensions.Logging;
using TMConcept.Speech.AhenkCep;

namespace TMConcept.Speech.Speech;

/// <summary>Ahenk Cep in the speech worker: the request's speaker is the style, its speed the speed (1 when none is given).</summary>
internal sealed class AhenkCepWorkerSession(IAhenkCepSynthesizer ahenk, Core.Speech.IWaveFile waves) : WorkerSessionBase(waves)
{
    /// <inheritdoc />
    public override SpeechWorkerReply Speak(SpeechWorkerRequest request, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(logger);
        var samples = ahenk.Speak(request.Text, request.Speaker, request.Speed > 0 ? request.Speed : 1f);
        if (samples.Length == 0)
        {
            return Failed("The voice produced no audio for the text.");
        }

        var reply = Written(request, samples, AhenkCepModel.SampleRate);
        logger.LogInformation("Ahenk Cep: {Pieces} pieces, {Frames} frames", ahenk.Last.Pieces, ahenk.Last.Frames);
        return reply;
    }

    /// <inheritdoc />
    protected override void Release() => ahenk.Dispose();
}
