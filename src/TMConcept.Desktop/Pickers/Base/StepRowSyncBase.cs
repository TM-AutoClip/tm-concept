using System.Collections.ObjectModel;
using TMConcept.Desktop.Collections;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Pickers;

/// <summary>
/// The in-place update of a card (<see cref="IStepRowSync"/>): a list is brought to the wanted entries with the fewest changes
/// (<see cref="CollectionSync"/>), an entry equal to a shown one (the entries are records: same model object, label, colour and notes) stays
/// the shown object; a subclass says which cards are kept and copies the choice.
/// </summary>
public abstract class StepRowSyncBase : IStepRowSync
{
    /// <inheritdoc />
    public abstract bool CanKeep(StepModelRowViewModel shown, StepModelRowViewModel fresh);

    /// <inheritdoc />
    public StepModelRowViewModel Apply(StepModelRowViewModel shown, StepModelRowViewModel fresh)
    {
        ArgumentNullException.ThrowIfNull(shown);
        ArgumentNullException.ThrowIfNull(fresh);
        Lists(shown, fresh);
        Choice(shown, fresh);
        return shown;
    }

    /// <summary>Brings the card's lists to the fresh card's.</summary>
    protected abstract void Lists(StepModelRowViewModel shown, StepModelRowViewModel fresh);

    /// <summary>Puts the fresh card's choice on the shown card (its entries are the shown card's objects by now).</summary>
    protected abstract void Choice(StepModelRowViewModel shown, StepModelRowViewModel fresh);

    /// <summary>Brings <paramref name="target"/> to <paramref name="wanted"/>, an equal entry keeping the object shown.</summary>
    protected static void Sync<T>(ObservableCollection<T> target, IEnumerable<T> wanted)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(wanted);
        CollectionSync.Apply(target, wanted.Select(w => Same(target, w) ?? w).ToList());
    }

    /// <summary>The shown entry equal to <paramref name="item"/> (null when none or <paramref name="item"/> is null).</summary>
    protected static T? Same<T>(IEnumerable<T> shown, T? item)
        where T : class =>
        item is null ? null : shown.FirstOrDefault(s => EqualityComparer<T>.Default.Equals(s, item));
}
