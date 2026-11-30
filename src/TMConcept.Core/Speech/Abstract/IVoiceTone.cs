using TMConcept.Core.Profiles;

namespace TMConcept.Core.Speech;

/// <summary>
/// The channel's tone for the voices that take instructions (0.1.72, report "concept-konu-istem-yatay" §4: OpenAI's <c>instructions</c>,
/// Gemini's style): until 0.1.71 the channel's tone never reached the voice, so a calm documentary channel was read like an advert.
/// </summary>
public interface IVoiceTone
{
    /// <summary>The instruction text of <paramref name="profile"/> (English; empty = none).</summary>
    string Of(Profile profile);
}
