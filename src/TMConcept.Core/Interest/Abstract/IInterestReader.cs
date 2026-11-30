using TMConcept.Core.Profiles;

namespace TMConcept.Core.Interest;

/// <summary>
/// A profile's weighted interest read from its concepts, videos and votes (release 3, the developer's decisions 1 and 2 of 29 Nov 2026): it
/// replaces "producing a video is no like" (§21). The topic suggestions get the themes, the concept prompts the liked tellings.
/// </summary>
public interface IInterestReader
{
    /// <summary>The profile's interest now.</summary>
    Task<ChannelInterest> ReadAsync(Profile profile, CancellationToken cancellationToken);
}
