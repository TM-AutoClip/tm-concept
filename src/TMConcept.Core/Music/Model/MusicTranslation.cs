namespace TMConcept.Core.Music;

/// <summary>The music prompt form's free texts in English (music 2, K9; <see cref="IMusicPromptTranslator"/>).</summary>
/// <param name="Texts">The English texts, one per asked text, in its order.</param>
/// <param name="Usd">What the call cost.</param>
/// <param name="Model">The model that translated (its name).</param>
public sealed record MusicTranslation(IReadOnlyList<string> Texts, decimal Usd, string Model) : IMusicTranslation;
