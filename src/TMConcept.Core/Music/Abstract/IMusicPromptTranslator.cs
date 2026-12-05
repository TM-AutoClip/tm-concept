namespace TMConcept.Core.Music;

/// <summary>
/// "İngilizceye çevir" on the music prompt form (music 2, 3 Dec 2026; report <c>concept-sahne-muzik-plani</c> §5, K9): the form's free texts
/// (the prompt, the negative prompt, the themes, the user's own instruments) in natural English for a model that understands only English,
/// written by the profile's concept model (the text model the user chose for writing; no other model is picked for it) in ONE call, only
/// when the user presses the button. The call is a run of its own (<see cref="Runs.RunKind.MusicTranslation"/>), so the month's spending
/// counts it. The words to sing are never translated (they are sung as written).
/// </summary>
public interface IMusicPromptTranslator
{
    /// <summary>
    /// <paramref name="texts"/> in English, in their order (an empty text stays empty and is not sent). A profile without a ready concept model
    /// throws <see cref="Models.ModelNotReadyException"/>; a failed call <see cref="Providers.ProviderException"/>; an unreadable or incomplete
    /// answer <see cref="MusicGenerationException"/> (<see cref="MusicFailure.Translation"/>). The concept model is the one of
    /// <paramref name="scope"/>'s direction (plan 0.1.92: the direction chosen on the pages).
    /// </summary>
    Task<IMusicTranslation> TranslateAsync(IReadOnlyList<string> texts, Profiles.ChoiceScope? scope, CancellationToken cancellationToken);
}
