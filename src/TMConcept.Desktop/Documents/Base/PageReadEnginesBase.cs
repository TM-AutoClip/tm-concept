using TMConcept.Core.Documents;
using TMConcept.Core.Models;
using TMConcept.Core.Runs;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Documents;

/// <summary>
/// The engine's run (<see cref="IPageReadEngines"/>): one place ends it with the read's outcome (an add and a read of missing pages had the
/// same try/finally twice); a subclass picks, installs and starts the engine and ends its run.
/// </summary>
public abstract class PageReadEnginesBase : IPageReadEngines
{
    /// <inheritdoc />
    public abstract CatalogModel? TextModel(StepPickerViewModel? picker);

    /// <inheritdoc />
    public abstract Task<PageEngine?> StartAsync(StepPickerViewModel? picker, Guid profile, string name, int pages, ICollection<string> notes,
        CancellationToken cancellationToken);

    /// <inheritdoc />
    public async Task<DocumentAddResult> RunAsync(PageEngine? engine, Func<Task<DocumentAddResult>> read, Func<DocumentAddResult, Task> told)
    {
        ArgumentNullException.ThrowIfNull(read);
        ArgumentNullException.ThrowIfNull(told);
        var status = RunStatus.Failed;
        var error = string.Empty;
        try
        {
            var result = await read().ConfigureAwait(true);
            status = RunStatus.Succeeded;
            await told(result).ConfigureAwait(true);
            return result;
        }
        catch (OperationCanceledException)
        {
            status = RunStatus.Canceled;
            error = "canceled";
            throw;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            throw;
        }
        finally
        {
            if (engine is not null)
            {
                await FinishAsync(engine, status, error).ConfigureAwait(true);
            }
        }
    }

    /// <summary>Ends the engine's run (its pages, outcome and cost are saved) and lets the local OCR's models go.</summary>
    protected abstract Task FinishAsync(PageEngine engine, RunStatus status, string error);
}
