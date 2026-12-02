using Microsoft.EntityFrameworkCore;
using TMConcept.Core.Profiles;
using TMConcept.Storage.Database;

namespace TMConcept.Storage.Stores;

/// <summary><see cref="IProfileChoiceRows"/>: the table <c>profile_choices</c> (one row per profile and kind, removed with the profile).</summary>
public sealed class ProfileChoiceRows(ConceptDatabase database) : IProfileChoiceRows
{
    /// <inheritdoc />
    public async Task<string?> GetAsync(Guid profileId, ProfileChoiceKind kind, CancellationToken cancellationToken)
    {
        return await database.ReadAsync<string?>(async db =>
        {
            var row = await db.ProfileChoices.AsNoTracking().FirstOrDefaultAsync(c => c.ProfileId == profileId && c.Kind == kind, cancellationToken)
                .ConfigureAwait(false);
            return row?.Json;
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<StoredProfileChoice>> AllAsync(ProfileChoiceKind kind, CancellationToken cancellationToken)
    {
        return await database.ReadAsync<IReadOnlyList<StoredProfileChoice>>(async db =>
        {
            return await db.ProfileChoices.AsNoTracking().Where(c => c.Kind == kind).Select(c => new StoredProfileChoice(c.ProfileId, c.Json))
                .ToListAsync(cancellationToken).ConfigureAwait(false);
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task SaveAsync(Guid profileId, ProfileChoiceKind kind, string json, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(json);
        await database.WriteAsync(async db =>
        {
            var row = new ProfileChoiceRow { ProfileId = profileId, Kind = kind, Json = json };
            await db.UpsertAsync(row, c => c.ProfileId == profileId && c.Kind == kind, cancellationToken).ConfigureAwait(false);
        }, cancellationToken).ConfigureAwait(false);

        // No settings notice (0.1.82 review): only the video page's own choice sections write these rows, and its own choice must not
        // make it, or the concepts page's model bar, read everything again.
    }
}
