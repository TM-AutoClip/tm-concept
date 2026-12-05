using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace TMConcept.Storage.Database;

/// <summary>
/// Version0192Direction (plan 0.1.92: step models, video choices and topic memory per direction): the step model choices
/// (<c>profile_step_models</c>) and the video page's choices (<c>profile_choices</c>) got the direction as part of their key. The step gave
/// every existing row the first direction (the column's default); here every profile's rows move to the direction the profile has chosen
/// (its stored last chosen direction, the one a job without a concept takes and its choices were last made in), so every choice stays where
/// the user made it and the other direction starts empty (no default model, no copy: "Öbür yöndekileri kopyala" is the user's). Nothing is
/// deleted; EF Core LINQ only (no SQL). Only the profile's id and direction are read (plan 0.1.92 review): the step runs on the schema of its
/// own version, so a column a later step adds to <c>profiles</c> is not there yet while it runs.
/// </summary>
internal sealed class Version0192DirectionDataStep() : MigrationDataStepBase("Version0192Direction")
{
    /// <inheritdoc />
    protected override async Task RunCoreAsync(ConceptDbContext db, ILogger logger, CancellationToken cancellationToken)
    {
        var profiles = await db.Profiles.Select(p => new { p.Id, p.Format }).ToListAsync(cancellationToken).ConfigureAwait(false);
        int steps = 0, choices = 0;
        foreach (var profile in profiles)
        {
            var id = profile.Id;
            var format = profile.Format;
            steps += await db.ProfileStepModels.Where(s => s.ProfileId == id && s.Format != format)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.Format, format), cancellationToken).ConfigureAwait(false);
            choices += await db.ProfileChoices.Where(c => c.ProfileId == id && c.Format != format)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.Format, format), cancellationToken).ConfigureAwait(false);
        }

        logger.LogInformation("Version0192Direction: the choices of {Profiles} profiles kept in their chosen direction ({Steps} step models and {Choices} video choices moved)",
            profiles.Count, steps, choices);
    }
}
