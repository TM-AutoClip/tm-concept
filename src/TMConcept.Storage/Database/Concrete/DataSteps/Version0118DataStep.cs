using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Concepts;

namespace TMConcept.Storage.Database;

/// <summary>
/// Version0118: 0.1.17 blocked every topic suggestion for good and never recorded which ones got a concept; they keep that meaning
/// (<see cref="TopicOutcome.Picked"/>), or a topic that already has a concept would come back as "recently shown". Only the suggestions made
/// from 0.1.18 on may come again.
/// </summary>
internal sealed class Version0118DataStep() : MigrationDataStepBase("Version0118")
{
    /// <inheritdoc />
    protected override async Task RunCoreAsync(ConceptDbContext db, ILogger logger, CancellationToken cancellationToken) =>
        await db.TopicSuggestions.ExecuteUpdateAsync(u => u.SetProperty(t => t.Outcome, TopicOutcome.Picked), cancellationToken).ConfigureAwait(false);
}
