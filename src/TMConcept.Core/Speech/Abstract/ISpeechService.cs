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

/// <summary>The contract of <see cref="SpeechService"/> (code layout 3: every service of Core is bound to an interface and reached through it).</summary>
public interface ISpeechService
{
    /// <summary>Every engine.</summary>
    IReadOnlyList<ISpeechEngine> Engines { get; }

    /// <summary>The engine of a narration model; null when the app has none for it.</summary>
    ISpeechEngine? EngineOf(CatalogModel model);

    /// <summary>The narration of a profile in a direction (its saved choice, plan 0.1.92) for text in <paramref name="language"/>; null when it is off.</summary>
    Task<SpeechSetup?> ResolveAsync(ChoiceScope? scope, string language, CancellationToken cancellationToken);

    /// <summary>
    /// The narration of a choice (a page's own one: "Listen") for text in <paramref name="language"/>. A voice that does not speak that
    /// language is refused (<see cref="SpeechException"/>, code "language"): an English-only voice never reads Turkish text, even when an
    /// older choice of the profile still names it.
    /// </summary>
    Task<SpeechSetup> SetupAsync(StepModelChoice choice, string language, CancellationToken cancellationToken);

    /// <summary>
    /// The narration of a choice for a video of <paramref name="profile"/> (its content language), with the channel's tone for a voice that takes
    /// instructions (0.1.72, <see cref="IVoiceTone"/>).
    /// </summary>
    Task<SpeechSetup> SetupAsync(StepModelChoice choice, Profile profile, CancellationToken cancellationToken);

    /// <summary>Speaks into <paramref name="outputWav"/> (from the cache when the same text was spoken before).</summary>
    Task<SpeechClip> SynthesizeAsync(SpeechSetup setup, string language, string text, string outputWav, CancellationToken cancellationToken);

    /// <summary>Speaks with a delivery (0.1.35, <see cref="SpeechDeliveries"/>; only the voices that know it act on it).</summary>
    Task<SpeechClip> SynthesizeAsync(SpeechSetup setup, string language, string text, string delivery, string outputWav, CancellationToken cancellationToken);

    /// <summary>
    /// Speaks into <paramref name="outputWav"/> with <paramref name="extra"/> dictionary words applied first (the settings page listens to a
    /// word before it is saved).
    /// </summary>
    Task<SpeechClip> SynthesizeAsync(SpeechSetup setup, string language, string text, string outputWav, IReadOnlyList<PronunciationRule> extra,
        CancellationToken cancellationToken);

    /// <summary>
    /// The narration step is over: a local voice is unloaded (its worker ends). A voice on the graphics card is freed through the coordinator
    /// (only when nobody uses it now); a voice on the processor directly. Online voices hold nothing. Never throws for an unload that fails.
    /// </summary>
    Task ReleaseAsync(SpeechSetup setup, CancellationToken cancellationToken);
}
