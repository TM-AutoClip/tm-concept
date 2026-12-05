namespace TMConcept.Core.Profiles;

/// <summary>
/// The table of a profile's video page choices (<c>profile_choices</c>, S1, 28 Nov 2026): one JSON document per profile, direction (plan
/// 0.1.92, <see cref="ChoiceScope"/>) and <see cref="ProfileChoiceKind"/>, removed with the profile. Read and written only through <see cref="IProfileChoiceStore{T}"/>.
/// </summary>
public interface IProfileChoiceRows
{
    /// <summary>The stored JSON of a choice; null when none was saved.</summary>
    Task<string?> GetAsync(ChoiceScope scope, ProfileChoiceKind kind, CancellationToken cancellationToken);

    /// <summary>The stored JSON of <paramref name="kind"/> for every profile and direction (0.1.76: which picked music files are still used).</summary>
    Task<IReadOnlyList<StoredProfileChoice>> AllAsync(ProfileChoiceKind kind, CancellationToken cancellationToken);

    /// <summary>Saves the JSON of a choice (added or replaced).</summary>
    Task SaveAsync(ChoiceScope scope, ProfileChoiceKind kind, string json, CancellationToken cancellationToken);
}
