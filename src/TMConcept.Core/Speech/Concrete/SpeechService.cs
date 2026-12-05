using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Models;
using TMConcept.Core.Paths;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Profiles;
using TMConcept.Core.Pronunciation;

namespace TMConcept.Core.Speech;

/// <summary>
/// The narration step: a local model names its engine by its id ("local/supertonic"), an online model by its provider. The choice comes
/// from the profile's choice made on the video page (off = a silent video). A cache keeps every spoken text: the key is the SHA-256 of
/// text, engine, model, voice and speed, so a repeated scene is not spoken (or paid) twice. The text is put through the language's
/// pronunciation dictionary first (<see cref="PronunciationService"/>: "Viking" is read "Vikink" in Turkish); the key is that of the spoken
/// text, so a changed dictionary word is spoken again. Turkish text is then read out by the Turkish normalizer (numbers, dates,
/// abbreviations, units; <see cref="TurkishSpeechTextNormalizer"/>) for every voice, local and online. Subtitles never see the spoken text.
/// Every spoken clip is made inside a graphics card lease (<see cref="IGpuCoordinator"/>): the sherpa-onnx voices (Ahenk Cep included) run
/// on the processor and never wait; a Python voice on an NVIDIA card takes the card (the model that was on it is unloaded first).
/// Every clip loses its dead air before it is used or cached (<see cref="NarrationSilence"/>, 0.1.24).
/// <see cref="ReleaseAsync"/> frees a local voice when the narration step ends, so the card (and the main memory) is free for the next step.
/// </summary>
public sealed class SpeechService(IEnumerable<ISpeechEngine> engines, IStepModelResolver resolver, IAppPaths paths, IPronunciationService pronunciations,
    IGpuCoordinator gpu, IModelDirectory models, IVoiceTone tones, IWaveTempo tempo, INarrationSilence silence, ILogger<SpeechService> logger,
    IWaveFile waves) : ISpeechService
{
    /// <summary>Every engine.</summary>
    public IReadOnlyList<ISpeechEngine> Engines { get; } = engines.ToList();

    /// <summary>The engine of a narration model; null when the app has none for it.</summary>
    public ISpeechEngine? EngineOf(CatalogModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return model.Origin == ModelOrigin.Local
            ? Engines.FirstOrDefault(e => e.IsLocal && e.Code == model.Id)
            : Engines.FirstOrDefault(e => !e.IsLocal && e.Code == model.Provider);
    }

    /// <summary>The narration of a profile in a direction (its saved choice, plan 0.1.92) for text in <paramref name="language"/>; null when it is off.</summary>
    public async Task<SpeechSetup?> ResolveAsync(ChoiceScope? scope, string language, CancellationToken cancellationToken)
    {
        var choice = await resolver.ChoiceAsync(PipelineSteps.Speech, scope, cancellationToken).ConfigureAwait(false);
        return StepModelResolver.IsOff(choice) ? null : await SetupAsync(choice!, language, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// The narration of a choice (a page's own one: "Listen") for text in <paramref name="language"/>. A voice that does not speak that
    /// language is refused (<see cref="SpeechException"/>, code "language"): an English-only voice never reads Turkish text, even when an
    /// older choice of the profile still names it.
    /// </summary>
    public async Task<SpeechSetup> SetupAsync(StepModelChoice choice, string language, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(choice);
        ResolvedModel model;
        try
        {
            model = await resolver.ResolveAsync(PipelineSteps.Speech, choice, cancellationToken).ConfigureAwait(false);
        }
        catch (ModelNotReadyException ex)
        {
            throw new SpeechException("The narration model is not ready: " + ex.Message, ex) { Code = "model" };
        }

        var engine = EngineOf(model.Model) ?? throw new SpeechException($"{model.Model.Provider}/{model.Model.Id} has no voice engine.") { Code = "model" };
        if (!engine.Supports(language))
        {
            logger.LogWarning("Narration refused: {Engine} does not speak the content language {Language}", engine.Code, language);
            throw new SpeechException($"{engine.Name} does not speak the content language ({language}); choose another voice on the video page.") { Code = "language" };
        }

        if (engine.IsLocal && !engine.Ready)
        {
            throw new SpeechException($"{engine.Name} is not installed. It is installed when a process that uses it starts (after a confirmation).") { Code = "missing" };
        }

        var options = StepModelResolver.Options(choice);
        return new SpeechSetup(engine, model.Model, engine.IsLocal ? null : model, options.Voice,
            Math.Clamp(options.Speed, ProfileLimits.SpeedMin, ProfileLimits.SpeedMax));
    }

    /// <summary>
    /// The narration of a choice for a video of <paramref name="profile"/> (its content language), with the channel's tone for a voice that takes
    /// instructions (0.1.72, <see cref="IVoiceTone"/>).
    /// </summary>
    public async Task<SpeechSetup> SetupAsync(StepModelChoice choice, Profile profile, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(profile);
        var setup = await SetupAsync(choice, profile.ContentLanguage, cancellationToken).ConfigureAwait(false);
        return setup.Engine.TakesInstructions(setup.Model) ? setup with { Tone = tones.Of(profile) } : setup;
    }

    /// <summary>Speaks into <paramref name="outputWav"/> (from the cache when the same text was spoken before).</summary>
    public Task<SpeechClip> SynthesizeAsync(SpeechSetup setup, string language, string text, string outputWav, CancellationToken cancellationToken) =>
        SynthesizeAsync(setup, language, text, outputWav, [], cancellationToken);

    /// <summary>Speaks with a delivery (0.1.35, <see cref="SpeechDeliveries"/>; only the voices that know it act on it).</summary>
    public Task<SpeechClip> SynthesizeAsync(SpeechSetup setup, string language, string text, string delivery, string outputWav, CancellationToken cancellationToken) =>
        SpeakAsync(setup, language, text, outputWav, [], delivery ?? string.Empty, cancellationToken);

    /// <summary>
    /// Speaks into <paramref name="outputWav"/> with <paramref name="extra"/> dictionary words applied first (the settings page listens to a
    /// word before it is saved).
    /// </summary>
    public Task<SpeechClip> SynthesizeAsync(SpeechSetup setup, string language, string text, string outputWav, IReadOnlyList<PronunciationRule> extra,
        CancellationToken cancellationToken) => SpeakAsync(setup, language, text, outputWav, extra, string.Empty, cancellationToken);

    private async Task<SpeechClip> SpeakAsync(SpeechSetup setup, string language, string text, string outputWav, IReadOnlyList<PronunciationRule> extra,
        string delivery, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(setup);
        var voice = setup.Voice.Length > 0 ? setup.Voice : setup.Engine.Voices(language).FirstOrDefault()?.Id ?? string.Empty;
        var spoken = await pronunciations.PrepareAsync(text, language, extra, cancellationToken).ConfigureAwait(false);
        // 0.1.72: the channel's tone changes how a voice that takes instructions speaks, so it is part of that voice's key.
        var tone = setup.Engine.TakesInstructions(setup.Model) ? setup.Tone : string.Empty;
        var keyed = (delivery.Length > 0 ? spoken + "\u001e" + delivery : spoken) + (tone.Length > 0 ? "\u001f" + tone : string.Empty);
        var cache = Path.Combine(paths.WorkDirectory, "speech-cache", VoiceTag(voice) + "-" + Key(keyed, setup.Engine.Code, setup.Model.Id, voice, setup.Speed) + ".wav");
        Directory.CreateDirectory(Path.GetDirectoryName(outputWav)!);
        if (File.Exists(cache))
        {
            // A clip cached before 0.1.24 was not trimmed yet: trimming again changes nothing in a trimmed one.
            File.Copy(cache, outputWav, overwrite: true);
            return new SpeechClip(outputWav, Trimmed(outputWav, setup.Engine.Code), spoken.Length, 0, setup.Engine.Code);
        }

        SpeechClip clip;
        var lease = await gpu.AcquireAsync(setup.Model, cancellationToken).ConfigureAwait(false);
        await using (lease.ConfigureAwait(false))
        {
            clip = await setup.Engine.SynthesizeAsync(new SpeechRequest(spoken, language, voice, setup.Speed, outputWav, setup.Online, delivery, tone), cancellationToken)
                .ConfigureAwait(false);
        }

        if (!setup.Engine.HandlesSpeed && Math.Abs(setup.Speed - 1) >= WaveTempo.Tolerance)
        {
            // A voice without a speed of its own: the clip is stretched to the chosen speed (before 0.1.24 the speed was dropped for it).
            clip = clip with { DurationMs = await Task.Run(() => Stretch(outputWav, setup), cancellationToken).ConfigureAwait(false) };
        }

        var spokenMs = clip.DurationMs;
        clip = clip with { DurationMs = Trimmed(outputWav, setup.Engine.Code) };
        Directory.CreateDirectory(Path.GetDirectoryName(cache)!);
        File.Copy(outputWav, cache, overwrite: true);
        logger.LogInformation("Spoke {Characters} characters with {Engine} at speed {Speed:0.00} ({Ms} ms, {Cut} ms of silence cut)", clip.Characters,
            setup.Engine.Code, setup.Speed, clip.DurationMs, Math.Max(0, spokenMs - clip.DurationMs));
        return clip;
    }

    /// <summary>The clip's new length after stretching it to the setup's speed; a clip that is not mono 16-bit PCM stays as the voice made it.</summary>
    private long Stretch(string wav, SpeechSetup setup)
    {
        try
        {
            return tempo.Apply(wav, setup.Speed);
        }
        catch (InvalidDataException ex)
        {
            logger.LogWarning(ex, "{Engine}: the clip could not be brought to speed {Speed:0.00}; it keeps the voice's own speed", setup.Engine.Code, setup.Speed);
            return waves.DurationMs(wav);
        }
    }

    /// <summary>
    /// The clip without dead air (<see cref="NarrationSilence"/>: the scenes follow the narration, so a voice's long silences were empty
    /// stretches of video); its new length. A format the trim does not read is kept as it is, with a note in the log.
    /// </summary>
    private long Trimmed(string wav, string engine)
    {
        if (silence.Trim(wav) is { } ms)
        {
            return ms;
        }

        logger.LogWarning("The clip of {Engine} is in a WAV format the silence trim does not read; its silences are kept", engine);
        return waves.DurationMs(wav);
    }

    /// <summary>
    /// The narration step is over: a local voice is unloaded (its worker ends). A voice on the graphics card is freed through the coordinator
    /// (only when nobody uses it now); a voice on the processor directly. Online voices hold nothing. Never throws for an unload that fails.
    /// </summary>
    public async Task ReleaseAsync(SpeechSetup setup, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(setup);
        if (!setup.Engine.IsLocal || models.Get(setup.Model) is not ILocalModel local)
        {
            return;
        }

        try
        {
            if (local.Device == ModelDevice.Gpu)
            {
                if (ReferenceEquals(gpu.Loaded, local))
                {
                    await gpu.FreeAsync(cancellationToken).ConfigureAwait(false);
                }
            }
            else
            {
                await local.UnloadAsync(cancellationToken).ConfigureAwait(false);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "The voice {Engine} could not be unloaded after the narration", setup.Engine.Code);
        }
    }

    /// <summary>
    /// The start of a cached clip's name: the same for every clip of one voice (0.1.28), so deleting a voice sample finds the narration made
    /// with it (<see cref="VoiceSampleLibrary.DeleteAsync"/>). The first 12 hex characters of the voice id's SHA-256.
    /// </summary>
    public static string VoiceTag(string voice)
    {
        ArgumentNullException.ThrowIfNull(voice);
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(voice)))[..12];
    }

    /// <summary>The cache key of a clip (text, engine, model, voice and speed).</summary>
    public static string Key(string text, string engine, string model, string voice, double speed) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\u001f', text, engine, model, voice,
            speed.ToString("0.00", CultureInfo.InvariantCulture)))));
}
