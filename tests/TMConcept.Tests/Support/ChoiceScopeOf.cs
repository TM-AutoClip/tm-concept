using TMConcept.Core.Concepts;
using TMConcept.Core.Profiles;

namespace TMConcept.Tests;

/// <summary>
/// Plan 0.1.92: the profile and direction a test's choices are kept under, as the app builds it (<see cref="IChoiceScopes"/>): a profile's
/// chosen direction, a concept's own direction.
/// </summary>
internal static class ChoiceScopeOf
{
    /// <summary>The scope of the direction chosen for <paramref name="profile"/> (its last chosen direction).</summary>
    public static ChoiceScope Scope(this Profile profile) => new(profile.Id, profile.Format);

    /// <summary>The scope of <paramref name="concept"/>'s video: its profile, its own direction.</summary>
    public static ChoiceScope Scope(this Concept concept) => new(concept.ProfileId, concept.Format);
}
