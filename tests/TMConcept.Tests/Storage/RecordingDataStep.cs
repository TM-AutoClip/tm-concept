using Microsoft.Extensions.Logging;
using TMConcept.Storage.Database;

namespace TMConcept.Tests.Storage;

/// <summary>An app data step that also writes its step's name to <paramref name="ran"/> when it runs (in the order they run).</summary>
internal sealed class RecordingDataStep(IMigrationDataStep step, List<string> ran) : IMigrationDataStep
{
    public string Migration => step.Migration;

    public async Task RunAsync(ConceptDbContext db, ILogger logger, CancellationToken cancellationToken)
    {
        ran.Add(step.Migration);
        await step.RunAsync(db, logger, cancellationToken);
    }
}
