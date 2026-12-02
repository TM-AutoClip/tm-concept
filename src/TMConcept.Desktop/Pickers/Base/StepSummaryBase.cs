using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Pickers;

/// <summary>The models bar's line (<see cref="IStepSummary"/>): the parts of every card joined by " · "; a subclass writes a card's parts.</summary>
public abstract class StepSummaryBase : IStepSummary
{
    /// <inheritdoc />
    public string Of(IEnumerable<StepModelRowViewModel> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        return string.Join(" · ", rows.SelectMany(Parts));
    }

    /// <summary>The parts of one card.</summary>
    protected abstract IEnumerable<string> Parts(StepModelRowViewModel row);
}
