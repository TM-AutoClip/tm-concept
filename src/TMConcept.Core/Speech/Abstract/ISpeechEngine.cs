using TMConcept.Core.Tools;

namespace TMConcept.Core.Speech;

/// <summary>
/// A voice engine: local (a model file on this computer, free) or online (a provider, paid; the key comes with the request). Engines come
/// from DI; a profile names one by <see cref="Code"/>. The voices are the engine's own (<see cref="Voices"/>); an engine that copies a voice
/// lists the user's voice samples among them (<c>sample:&lt;id&gt;</c>, read from <see cref="IVoiceSampleStore"/> at synthesis time, no
/// training): Pocket TTS and Chatterbox speak only with a sample (<see cref="SpeaksOnlyWithSamples"/>), the Python voices that copy one
/// (XTTS-v2, VoxCPM2) take it next to their own. (Until 1 Dec 2026 this said "no voice cloning", which had not been true since the samples came.)
/// </summary>
public interface ISpeechEngine
{
    /// <summary>Code ("supertonic", or a provider code such as "openai").</summary>
    string Code { get; }

    /// <summary>Display name.</summary>
    string Name { get; }

    /// <summary>Runs on this computer.</summary>
    bool IsLocal { get; }

    /// <summary>Whether a content language is supported.</summary>
    bool Supports(string language);

    /// <summary>The engine's own voices.</summary>
    IReadOnlyList<SpeechVoice> Voices(string language);

    /// <summary>
    /// Whether the engine speaks at <see cref="SpeechRequest.Speed"/> itself. An engine without a speed of its own gets its clip time-stretched
    /// afterwards (<see cref="WaveTempo"/>), so the chosen speed reaches every voice.
    /// </summary>
    bool HandlesSpeed => true;

    /// <summary>
    /// Whether the engine's voices are only the user's own voice samples (Pocket TTS, Chatterbox: it speaks only with a sample). The model
    /// notes say "copies a voice" from this (S3, B9: before, the notes knew these engines by name).</summary>
    bool SpeaksOnlyWithSamples => false;

    /// <summary>
    /// Whether <paramref name="model"/> of this engine takes a free instruction about how to speak (0.1.72: OpenAI's <c>instructions</c>,
    /// Gemini's style): only such a voice gets the channel's tone (<see cref="SpeechSetup.Tone"/>), so the cache of every other voice is not
    /// split by it. Asked per model (review of 0.1.72): OpenAI's tts-1 family takes none, and a tone in its key paid its narration again.
    /// </summary>
    bool TakesInstructions(Models.CatalogModel model) => false;

    /// <summary>Whether the engine can speak now (a local model is installed).</summary>
    bool Ready { get; }

    /// <summary>Installs a local model (network; only after the user agreed). Online engines do nothing.</summary>
    Task InstallAsync(bool agreed, IProgress<ToolProgress>? progress, CancellationToken cancellationToken);

    /// <summary>Speaks <see cref="SpeechRequest.Text"/> into a WAV file.</summary>
    Task<SpeechClip> SynthesizeAsync(SpeechRequest request, CancellationToken cancellationToken);
}
