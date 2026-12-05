using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Logging;

namespace TMConcept.Storage.Database;

/// <summary>
/// The app's schema steps: the EF Core migrations in <c>Database/Concrete/Migrations</c>, written by <c>tools/database-step.ps1</c> (never by
/// hand, never as SQL). EF Core records each applied step in the file's <c>__EFMigrationsHistory</c> table and applies one step in its own
/// transaction. A step that must give the rows that were already there a value other than its new column's default has a data step
/// (<see cref="IMigrationDataStep"/>, EF Core LINQ, no SQL), looked up by the step's name (0.1.83: no if/else chain on the name): it runs right
/// after its step, on the same working copy (<see cref="SchemaUpgrader"/>), so a failure leaves the file as it was.
/// <list type="bullet">
/// <item>Version0118, Version0163, Version0165: <see cref="Version0118DataStep"/>, <see cref="Version0163DataStep"/>,
/// <see cref="Version0165DataStep"/>.</item>
/// <item>Version0172 (0.1.72, report "concept-konu-istem-yatay" §4): the profiles' content kind and the concepts' prompt version, both new
/// columns with an empty default (a profile keeps "taken from the channel content", an older concept has no prompt version); no data step.</item>
/// <item>Version0173 (release 3, report "concept-konu-istem-yatay" §1-§3): the concepts' topic and concept type, both new columns with an
/// empty default (an older concept has no known topic or type: its title still counts for the topic memory); no data step, every concept
/// is kept.</item>
/// <item>Version0189 (music 1): the music models' setting values (a new table); no data step.</item>
/// <item>Version0192 (music 3): no change of the mapping; its data step (<see cref="Version0192DataStep"/>) carries every profile's music choice
/// and every made video's frozen music into the shape of music 3 (one generated source, the ducking as a share of the level).</item>
/// <item>Version0190 (plan 0.1.90, the direction is the job's; made after Version0192 of the music group, named after its plan version): the
/// profile's one length column renamed to the vertical one, a horizontal length column, the concepts' direction and length; its data step
/// (<see cref="Version0190DataStep"/>) keeps every profile's old length in its own direction, gives the other direction its standard length and
/// every concept its profile's direction and length.</item>
/// <item>Version0192Direction (plan 0.1.92, step models and video choices per direction; Version0192 was taken by the music group): the
/// direction in the key of the step model choices and of the video page's choices; its data step (<see cref="Version0192DirectionDataStep"/>)
/// moves every profile's choices to the direction the profile has chosen, the other direction starts empty.</item>
/// <item>Version0193 (plan 0.1.93, the cover step): the videos' cover path (relative to the library) and cover state, both new columns with an
/// empty default (every earlier video has no cover asked for); no data step.</item>
/// <item>Version0195 (plan 0.1.95, the providers' common base): the table of the models a saved key cannot reach (<c>model_access</c>, deleted
/// with its key); a new table, no data step.</item>
/// </list>
/// </summary>
internal sealed class EfSchemaSteps : ISchemaSteps
{
    private readonly Dictionary<string, IMigrationDataStep> _dataSteps = new(StringComparer.Ordinal);

    /// <summary>Over the app's data steps (from the container); two for one step name are refused.</summary>
    public EfSchemaSteps(IEnumerable<IMigrationDataStep> dataSteps)
    {
        ArgumentNullException.ThrowIfNull(dataSteps);
        foreach (var step in dataSteps)
        {
            if (!_dataSteps.TryAdd(step.Migration, step))
            {
                throw new InvalidOperationException($"Two data steps for the schema step '{step.Migration}': at most one per step.");
            }
        }
    }

    /// <summary>The names of the steps that have a data step.</summary>
    public IReadOnlyCollection<string> DataSteps => _dataSteps.Keys;

    /// <inheritdoc />
    public IReadOnlyList<string> Known(ConceptDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        return db.Database.GetMigrations().ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> AppliedAsync(ConceptDbContext db, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);
        return (await db.Database.GetAppliedMigrationsAsync(cancellationToken).ConfigureAwait(false)).ToList();
    }

    /// <inheritdoc />
    public Task ApplyAsync(ConceptDbContext db, string step, ILogger logger, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(logger);
        return ApplyStepAsync(db, step, logger, cancellationToken);
    }

    private async Task ApplyStepAsync(ConceptDbContext db, string step, ILogger logger, CancellationToken cancellationToken)
    {
        await db.GetService<IMigrator>().MigrateAsync(step, cancellationToken).ConfigureAwait(false);
        if (_dataSteps.TryGetValue(SchemaUpgrader.Name(step), out var data))
        {
            await data.RunAsync(db, logger, cancellationToken).ConfigureAwait(false);
        }
    }
}
