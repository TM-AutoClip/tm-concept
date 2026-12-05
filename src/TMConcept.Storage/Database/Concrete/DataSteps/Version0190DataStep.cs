using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Frames;

namespace TMConcept.Storage.Database;

/// <summary>
/// Version0190 (plan 0.1.90, the direction is the job's): a profile carries a target length for each direction and a concept its own
/// direction and length. The step renamed the profile's one length column to the vertical one, so after it that column still holds the
/// profile's old length whatever its direction. Here every profile's old length goes to the field of its own direction
/// (<see cref="IFrameShape.WriteSeconds"/>), every other direction's field gets that shape's standard length
/// (<see cref="IFrameShape.SecondsStandard"/>, a number, never a model), and every concept of the profile is given the profile's direction
/// and old length, so a concept written before is made exactly as it would have been. Nothing is deleted; EF Core LINQ only (no SQL).
/// </summary>
internal sealed class Version0190DataStep(IFrameShapeCatalog frames) : MigrationDataStepBase("Version0190")
{
    /// <inheritdoc />
    protected override async Task RunCoreAsync(ConceptDbContext db, ILogger logger, CancellationToken cancellationToken)
    {
        // Tracked on purpose: the context reads without tracking by default, and the changed profiles are saved below.
        var profiles = await db.Profiles.AsTracking().ToListAsync(cancellationToken).ConfigureAwait(false);
        var concepts = 0;
        foreach (var profile in profiles)
        {
            var old = profile.TargetSecondsVertical;
            var own = frames.Of(profile.Format);
            foreach (var shape in frames.All)
            {
                shape.WriteSeconds(profile, shape.Format == own.Format ? old : shape.SecondsStandard);
            }

            var id = profile.Id;
            var format = own.Format;
            concepts += await db.Concepts.Where(c => c.ProfileId == id)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.Format, format).SetProperty(c => c.TargetSeconds, old), cancellationToken)
                .ConfigureAwait(false);
        }

        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        logger.LogInformation("Version0190: the lengths of {Profiles} profiles kept in their own direction, {Concepts} concepts given their profile's direction",
            profiles.Count, concepts);
    }
}
