using Microsoft.Extensions.Logging;

namespace TMConcept.Storage.Database;

/// <summary>
/// The data part of one schema step (0.1.83, code layout: before, one if/else chain on the step's name in <see cref="EfSchemaSteps"/>). A step
/// that must give the rows that were already there a value other than its new column's default has one: it runs right after its step, on the
/// same working copy (<see cref="SchemaUpgrader"/>), with EF Core LINQ only (no SQL), so a failure leaves the file as it was. At most one per
/// step name; every later data step is written this way (one sealed class, registered in <see cref="StorageModule"/>).
/// </summary>
internal interface IMigrationDataStep
{
    /// <summary>The name of the step it belongs to (<c>Version0118</c>; the step id without its time stamp, <see cref="SchemaUpgrader.Name"/>).</summary>
    string Migration { get; }

    /// <summary>Changes the rows that existed before the step (none in a new file); what it did goes to <paramref name="logger"/>.</summary>
    Task RunAsync(ConceptDbContext db, ILogger logger, CancellationToken cancellationToken);
}
