using TMConcept.Core.Profiles;

namespace TMConcept.Core.Interest;

/// <summary>
/// Sums the registered <see cref="IInterestSignal"/>s of a profile's past into its <see cref="ChannelInterest"/> (release 3): every signal
/// loses weight with its age, the topic scores are grouped into themes by their title words, the style scores by concept type.
/// </summary>
public interface IInterestProfiler
{
    /// <summary>
    /// The interest of <paramref name="items"/> (any order) for a channel writing in <paramref name="contentLanguage"/>; the words of
    /// <paramref name="channelContent"/> name no theme (on a Byzantine channel "Byzantine" is the channel, not a theme).
    /// </summary>
    ChannelInterest Build(IReadOnlyList<InterestItem> items, OutputLanguage contentLanguage, string? channelContent);
}
