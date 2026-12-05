namespace TMConcept.Storage.Database;

/// <summary>
/// One of a profile's video page choices as stored (<c>profile_choices</c>, S1, 28 Nov 2026; before they were fake rows among the step model
/// choices): the profile, the direction (plan 0.1.92), the kind and the choice as one JSON document (<see cref="Core.Render.CoreJsonContext"/>), so a field added to a
/// choice later needs no schema step. Removed with the profile.
/// </summary>
public sealed class ProfileChoiceRow : IEntity
{
    /// <summary>The profile.</summary>
    public Guid ProfileId { get; set; }

    /// <summary>The direction the choice is kept for (plan 0.1.92, stored as its number).</summary>
    public Core.Profiles.VideoFormat Format { get; set; }

    /// <summary>The kind of choice (stored as its number).</summary>
    public Core.Profiles.ProfileChoiceKind Kind { get; set; }

    /// <summary>The choice as JSON.</summary>
    public string Json { get; set; } = string.Empty;
}
