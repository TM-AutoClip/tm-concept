using TMConcept.Desktop.Guides;

namespace TMConcept.Desktop.Dialogs;

/// <summary>Shows a step-by-step guide (plan 0.1.98) in a window that goes through its steps one at a time.</summary>
public interface IGuideDialog
{
    /// <summary>Shows <paramref name="guide"/> until the window is closed (nothing when there is no window to show it over).</summary>
    Task ShowAsync(IGuideSteps guide);
}
