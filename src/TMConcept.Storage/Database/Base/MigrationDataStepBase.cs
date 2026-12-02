using Microsoft.Extensions.Logging;

namespace TMConcept.Storage.Database;

/// <summary>The common part of the data steps: the step name it is keyed by, checked once.</summary>
internal abstract class MigrationDataStepBase : IMigrationDataStep
{
    /// <summary>For the step named <paramref name="migration"/>.</summary>
    protected MigrationDataStepBase(string migration)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(migration);
        Migration = migration;
    }

    /// <inheritdoc />
    public string Migration { get; }

    /// <inheritdoc />
    public Task RunAsync(ConceptDbContext db, ILogger logger, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(logger);
        return RunCoreAsync(db, logger, cancellationToken);
    }

    /// <summary>The step's own data work (arguments checked).</summary>
    protected abstract Task RunCoreAsync(ConceptDbContext db, ILogger logger, CancellationToken cancellationToken);
}
