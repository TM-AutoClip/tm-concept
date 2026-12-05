using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Logging;
using TMConcept.Storage.Database;

namespace TMConcept.Tests;

/// <summary>
/// The app's schema steps (the real <see cref="EfSchemaSteps"/>) with one shortcut for a NEW file, used by the test
/// harnesses that need a created database (test speed, 5 Dec 2026). On an encrypted file every EF Core migrate call opens extra read-only
/// connections, and each derives the file's key again: the app's sixteen one-step calls took about 1.6 s per new database (measured), and
/// about 600 tests create one. A new file (its first step is pending) is brought to the newest step by one EF Core migrate call (the same
/// migrations, the same history rows, about 0.3 s); every step's data part still runs, in the steps' order, on the same open file (on a new
/// file it finds no rows). A file with any step applied (every upgrade test) goes through the app's steps unchanged.
/// <c>QuickNewFileSchemaStepsTests</c> proves the shortcut leaves the same schema and history as the app's own steps.
/// </summary>
internal sealed class QuickNewFileSchemaSteps : ISchemaSteps
{
    private readonly ConditionalWeakTable<ConceptDbContext, object> _migrated = new();
    private readonly ISchemaSteps _steps;
    private readonly Dictionary<string, IMigrationDataStep> _dataSteps;

    /// <summary>
    /// Over the app's own steps built here from <paramref name="dataSteps"/> (<see cref="EfSchemaSteps"/>): the shortcut and the app's steps
    /// read the one list, so they cannot use different data steps. The harnesses use this one.
    /// </summary>
    public QuickNewFileSchemaSteps(IReadOnlyList<IMigrationDataStep> dataSteps)
        : this(new EfSchemaSteps(dataSteps), dataSteps)
    {
    }

    /// <summary>Over other steps (<paramref name="steps"/>, a fake in the upgrade test) with the data steps of the shortcut.</summary>
    public QuickNewFileSchemaSteps(ISchemaSteps steps, IEnumerable<IMigrationDataStep> dataSteps)
    {
        _steps = steps;
        _dataSteps = dataSteps.ToDictionary(s => s.Migration, StringComparer.Ordinal);
    }

    /// <inheritdoc />
    public IReadOnlyList<string> Known(ConceptDbContext db) => _steps.Known(db);

    /// <inheritdoc />
    public Task<IReadOnlyList<string>> AppliedAsync(ConceptDbContext db, CancellationToken cancellationToken) => _steps.AppliedAsync(db, cancellationToken);

    /// <inheritdoc />
    public async Task ApplyAsync(ConceptDbContext db, string step, ILogger logger, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);
        var known = _steps.Known(db);
        if (!_migrated.TryGetValue(db, out _))
        {
            if (!string.Equals(step, known[0], StringComparison.Ordinal))
            {
                await _steps.ApplyAsync(db, step, logger, cancellationToken);
                return;
            }

            await db.GetService<IMigrator>().MigrateAsync(known[^1], cancellationToken);
            _migrated.Add(db, step);
        }

        if (_dataSteps.TryGetValue(SchemaUpgrader.Name(step), out var data))
        {
            await data.RunAsync(db, logger, cancellationToken);
        }
    }
}
