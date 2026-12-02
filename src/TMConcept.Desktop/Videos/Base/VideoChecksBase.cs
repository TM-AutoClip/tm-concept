using Microsoft.Extensions.Logging;
using TMConcept.Core.Videos;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Videos;

/// <summary>
/// The checklist's runs (<see cref="IVideoChecks"/>): only the newest run shows its gaps, a failure is logged and the list keeps what it
/// showed; a subclass gathers the facts and says what must still be chosen.
/// </summary>
public abstract class VideoChecksBase(ProductionChecklistViewModel checklist, ILogger logger) : IVideoChecks
{
    private int _check;

    /// <inheritdoc />
    public ProductionChecklistViewModel Checklist => checklist;

    /// <inheritdoc />
    public async Task CheckAsync(IModelChoices models)
    {
        ArgumentNullException.ThrowIfNull(models);
        var mine = ++_check;
        try
        {
            var facts = await FactsAsync(models).ConfigureAwait(true);
            if (mine == _check)
            {
                checklist.Apply(checklist.Rules.Gaps(facts));
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not OutOfMemoryException)
        {
            logger.LogWarning(ex, "The list of what is missing before production could not be made");
        }
    }

    /// <inheritdoc />
    public abstract string? MissingChoice(IModelChoices models);

    /// <summary>What the checklist's rules need to know about the page's choices now.</summary>
    protected abstract Task<ChecklistFacts> FactsAsync(IModelChoices models);
}
