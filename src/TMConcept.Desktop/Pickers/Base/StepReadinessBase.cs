using TMConcept.Desktop.Catalog;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Pickers;

/// <summary>
/// The order of the checks of <see cref="IStepReadiness.Refusal"/> (each over every card before the next: the first card that fails a check
/// says why); a subclass writes the checks, the licence prompts and the key gate.
/// </summary>
public abstract class StepReadinessBase : IStepReadiness
{
    /// <inheritdoc />
    public string? Refusal(IReadOnlyList<StepModelRowViewModel> rows, HardwareSnapshot hardware)
    {
        ArgumentNullException.ThrowIfNull(rows);
        return Checks(hardware).Select(check => rows.Select(check).FirstOrDefault(reason => reason is not null)).FirstOrDefault(reason => reason is not null);
    }

    /// <inheritdoc />
    public async Task<string?> LicensesAsync(IReadOnlyList<StepModelRowViewModel> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        foreach (var row in rows)
        {
            if (!await AcceptAsync(row).ConfigureAwait(true))
            {
                return Declined(row);
            }
        }

        return null;
    }

    /// <inheritdoc />
    public abstract Task<string?> KeysAsync(IReadOnlyList<StepModelRowViewModel> rows, CancellationToken cancellationToken);

    /// <summary>Asks for the terms <paramref name="row"/> needs; false when declined.</summary>
    protected abstract Task<bool> AcceptAsync(StepModelRowViewModel row);

    /// <summary>Marks the card whose terms were declined; the reason.</summary>
    protected abstract string Declined(StepModelRowViewModel row);

    /// <summary>The checks in their order; each marks its card and returns the reason, or null when the card passes.</summary>
    protected abstract IEnumerable<Func<StepModelRowViewModel, string?>> Checks(HardwareSnapshot hardware);
}
