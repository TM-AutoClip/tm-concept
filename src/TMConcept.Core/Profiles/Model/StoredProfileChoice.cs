namespace TMConcept.Core.Profiles;

/// <summary>One stored choice of a profile as it is kept (0.1.76: read for every profile at once by the music file usage check).</summary>
/// <param name="ProfileId">The profile.</param>
/// <param name="Json">The stored JSON.</param>
public sealed record StoredProfileChoice(Guid ProfileId, string Json) : IStoredProfileChoice;
