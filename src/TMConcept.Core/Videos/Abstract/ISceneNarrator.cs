using System.Globalization;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Diagnostics;
using TMConcept.Core.Markers;
using TMConcept.Core.Profiles;
using TMConcept.Core.Security;
using TMConcept.Core.Speech;

namespace TMConcept.Core.Videos;

/// <summary>Voices one scene's script into a clip (code layout: callers depend on this contract).</summary>
public interface ISceneNarrator
{
    /// <summary>
    /// The clip of scene <paramref name="number"/> (null when the script says nothing and has no pause). Each part's cost goes to
    /// <paramref name="paid"/> as soon as it is made, so what a later failure leaves behind is counted. Speech and file errors go up as they are, after one error line with the scene's narration text (masked, at most
    /// <see cref="ErrorTextRules.NarrationMaxBytes"/>).
    /// </summary>
    Task<SpeechClip?> VoiceAsync(SpeechSetup voice, string language, int number, string script, string work, NarrationPacing pacing, Action<decimal> paid, CancellationToken cancellationToken);
}
