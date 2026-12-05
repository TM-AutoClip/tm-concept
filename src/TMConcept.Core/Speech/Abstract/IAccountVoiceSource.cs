using TMConcept.Core.Keys;

namespace TMConcept.Core.Speech;

/// <summary>
/// An online provider that lists the voices of the user's account (0.1.47: ElevenLabs): <see cref="IAccountListSource{TItem}.FetchAsync"/>
/// reads every voice of the account the key belongs to (all pages).
/// </summary>
public interface IAccountVoiceSource : IAccountListSource<AccountVoice>;
