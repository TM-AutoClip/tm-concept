using Microsoft.EntityFrameworkCore;
using TMConcept.Core.Models;
using TMConcept.Core.Profiles;
using TMConcept.Storage.Database;

namespace TMConcept.Storage.Stores;

/// <summary>
/// <see cref="IStepModelStore"/>: each profile's choices in <c>profile_step_models</c>, one row per profile, direction and step (plan 0.1.92;
/// removed with the profile).
/// </summary>
public sealed class StepModelStore(ConceptDatabase database) : IStepModelStore
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<StepModelChoice>> ListAllAsync(Guid profileId, CancellationToken cancellationToken)
    {
        return await database.ReadAsync<IReadOnlyList<StepModelChoice>>(async db =>
        {
            return await db.ProfileStepModels.Where(s => s.ProfileId == profileId).ToListAsync(cancellationToken).ConfigureAwait(false);
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<StepModelChoice>> ListAsync(ChoiceScope scope, CancellationToken cancellationToken)
    {
        var (profileId, format) = scope;
        return await database.ReadAsync<IReadOnlyList<StepModelChoice>>(async db =>
        {
            return await db.ProfileStepModels.Where(s => s.ProfileId == profileId && s.Format == format).ToListAsync(cancellationToken).ConfigureAwait(false);
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<StepModelChoice?> GetAsync(string step, ChoiceScope scope, CancellationToken cancellationToken)
    {
        var (profileId, format) = scope;
        return await database.ReadAsync<StepModelChoice?>(async db =>
        {
            return await db.ProfileStepModels.FirstOrDefaultAsync(s => s.ProfileId == profileId && s.Format == format && s.Step == step, cancellationToken)
                .ConfigureAwait(false);
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task SaveAsync(StepModelChoice choice, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(choice);
        if (choice.ProfileId is not { } profileId)
        {
            throw new ArgumentException("A step choice belongs to a profile.", nameof(choice));
        }

        await database.WriteAsync(async db =>
        {
            var step = choice.Step;
            var format = choice.Format;
            await db.UpsertAsync(choice, s => s.ProfileId == profileId && s.Format == format && s.Step == step, cancellationToken).ConfigureAwait(false);
        }, cancellationToken).ConfigureAwait(false);
        database.Writes.Wrote(this);
    }

    /// <inheritdoc />
    public async Task ClearAsync(string step, ChoiceScope scope, CancellationToken cancellationToken)
    {
        var (profileId, format) = scope;
        await database.WriteAsync(async db =>
        {
            await db.ProfileStepModels.Where(s => s.ProfileId == profileId && s.Format == format && s.Step == step).ExecuteDeleteAsync(cancellationToken)
                .ConfigureAwait(false);
        }, cancellationToken).ConfigureAwait(false);
        database.Writes.Wrote(this);
    }
}
