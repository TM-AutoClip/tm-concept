using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Pickers;

/// <summary>
/// B6c (0.1.88; the slowness report's B6, left over from 0.1.80): a page's model cards are updated in place when the picker loads again (a
/// page visit after a settings change, a profile change, a local server found), instead of being cleared and built anew with every list redrawn.
/// A card of the same step keeps its object and its entries that did not change; only what changed is replaced.
/// </summary>
public interface IStepRowSync
{
    /// <summary>Whether <paramref name="shown"/> can take <paramref name="fresh"/>'s content in place (the same step, the same texts).</summary>
    bool CanKeep(StepModelRowViewModel shown, StepModelRowViewModel fresh);

    /// <summary>
    /// Brings <paramref name="shown"/> to <paramref name="fresh"/>'s entries, engines, voices and choice; an entry equal to one shown keeps the
    /// shown object (its list is not touched when nothing changed). Returns <paramref name="shown"/>.
    /// </summary>
    StepModelRowViewModel Apply(StepModelRowViewModel shown, StepModelRowViewModel fresh);
}
