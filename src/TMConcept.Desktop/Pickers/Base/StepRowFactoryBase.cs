using TMConcept.Core.Models;
using TMConcept.Core.Pipeline;
using TMConcept.Desktop.Catalog;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Pickers;

/// <summary>
/// The card of a step (<see cref="IStepRowFactory"/>): a subclass makes the empty card, lists its entries and engines and shows the saved
/// choice; the base fills them in that order.
/// </summary>
public abstract class StepRowFactoryBase : IStepRowFactory
{
    /// <inheritdoc />
    public StepModelRowViewModel Create(PipelineStep step, StepModelChoice? saved, string language, HardwareSnapshot hardware)
    {
        ArgumentNullException.ThrowIfNull(step);
        ArgumentNullException.ThrowIfNull(language);
        var row = Card(step, language);
        foreach (var option in Options(step, language, hardware))
        {
            row.Options.Add(option);
        }

        row.ListTip = ListTip(row, language, hardware);
        foreach (var engine in Engines())
        {
            row.Engines.Add(engine);
        }

        Show(row, saved, language);
        return row;
    }

    /// <summary>The empty card: title, purpose, the "Recommended" chip.</summary>
    protected abstract StepModelRowViewModel Card(PipelineStep step, string language);

    /// <summary>The entries of the picker, none / off first.</summary>
    protected abstract IEnumerable<StepOption> Options(PipelineStep step, string language, HardwareSnapshot hardware);

    /// <summary>The "?" over the list.</summary>
    protected abstract string ListTip(StepModelRowViewModel row, string language, HardwareSnapshot hardware);

    /// <summary>The engines of the video code step's engine picker.</summary>
    protected abstract IEnumerable<EngineOption> Engines();

    /// <summary>Puts <paramref name="saved"/> on the filled card.</summary>
    protected abstract void Show(StepModelRowViewModel row, StepModelChoice? saved, string language);
}
