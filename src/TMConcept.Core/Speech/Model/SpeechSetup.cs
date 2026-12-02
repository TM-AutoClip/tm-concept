using TMConcept.Core.Models;

namespace TMConcept.Core.Speech;

/// <summary>
/// The narration of a profile: the engine, the catalog model, the resolved online model (null for a local voice), voice and speed;
/// <see cref="Tone"/> (0.1.72): the channel's tone for a voice that takes instructions (<see cref="IVoiceTone"/>; empty = none).
/// </summary>
public sealed record SpeechSetup(ISpeechEngine Engine, CatalogModel Model, ResolvedModel? Online, string Voice, double Speed) : ISpeechSetup
{
    /// <summary>The channel's tone (English instructions; only voices whose model <see cref="ISpeechEngine.TakesInstructions"/> get it).</summary>
    public string Tone { get; init; } = string.Empty;
}
