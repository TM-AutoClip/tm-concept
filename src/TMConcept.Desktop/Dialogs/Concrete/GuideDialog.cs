using Microsoft.Extensions.Logging;
using TMConcept.Desktop.Guides;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Os;
using TMConcept.Desktop.Startup;
using TMConcept.Desktop.Views;

namespace TMConcept.Desktop.Dialogs;

/// <summary><see cref="IGuideDialog"/> as a window over the active window (none = nothing is shown, which is logged).</summary>
public sealed class GuideDialog(IWindowHost host, IAppText text, IShellLauncher shell, ILogger<GuideDialog> logger) : IGuideDialog
{
    /// <inheritdoc />
    public async Task ShowAsync(IGuideSteps guide)
    {
        ArgumentNullException.ThrowIfNull(guide);
        if (host.Active is not { } owner)
        {
            logger.LogInformation("The guide of {Provider} was not shown: no window is open", guide.Provider);
            return;
        }

        logger.LogInformation("Showing the step-by-step guide of {Provider} ({Steps} steps)", guide.Provider, guide.Steps.Count);
        var model = new GuideStepperViewModel(guide, text, shell);
        var window = new GuideWindow { DataContext = model };
        model.CloseRequested += (_, _) => window.Close();
        await window.ShowDialog(owner).ConfigureAwait(true);
    }
}
