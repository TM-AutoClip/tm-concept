using TMConcept.Core.Profiles;
using TMConcept.Core.Text;

namespace TMConcept.Core.Channels;

/// <summary>
/// Guesses a channel's language from its titles (code layout 2: a service from DI, it decides; was a static class).
/// </summary>
public interface IChannelLanguageGuess
{
    /// <summary>The language of <paramref name="texts"/> (titles), or null when unsure.</summary>
    string? Guess(IEnumerable<string> texts);
}
