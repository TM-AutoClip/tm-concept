using Avalonia.Threading;
using TMConcept.Desktop.Dialogs;

namespace TMConcept.Tests.Fakes;

/// <summary>
/// Runs every install window without showing it and keeps each model; <see cref="Before"/> runs before the window's work and, when it returns
/// true, presses Cancel (the user stops the delete or the install). The progress reports are let through before it returns.
/// </summary>
internal sealed class FakeInstallDialog : IInstallDialog
{
    public List<InstallViewModel> Models { get; } = [];

    public Func<InstallViewModel, bool> Before { get; set; } = _ => false;

    public async Task<string> RunAsync(InstallViewModel model, Func<InstallViewModel, Task<string>> install)
    {
        Models.Add(model);
        if (Before(model))
        {
            model.Cancel();
        }

        var error = await install(model);
        for (var i = 0; i < 5; i++)
        {
            Dispatcher.UIThread.RunJobs();
            await Task.Yield();
        }

        model.Finish(error);
        return error;
    }
}
