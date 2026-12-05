using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TMConcept.Desktop.Guides;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Os;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Dialogs;

/// <summary>
/// The guide window (plan 0.1.98): one step at a time with its heading, its text and "Open the page" when the step is done on a page;
/// "Back" / "Next" move through the steps, the last step's button closes. The guide's notes (warnings) stay visible on every step.
/// </summary>
public sealed partial class GuideStepperViewModel(IGuideSteps guide, IAppText text, IShellLauncher shell) : ViewModelBase
{
    /// <summary>Raised when the window should close.</summary>
    public event EventHandler? CloseRequested;

    /// <summary>The guide's title.</summary>
    public string Title => text[guide.TitleKey];

    /// <summary>How many steps the guide has.</summary>
    public int Count => guide.Steps.Count;

    /// <summary>The shown step (0-based).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Number), nameof(Counter), nameof(StepTitle), nameof(StepText), nameof(HasLink), nameof(CanGoBack), nameof(IsLast),
        nameof(NextText))]
    [NotifyCanExecuteChangedFor(nameof(BackCommand))]
    public partial int Index { get; set; }

    /// <summary>The shown step's number (1-based), for the progress bar.</summary>
    public int Number => Index + 1;

    /// <summary>"Step 2 of 5".</summary>
    public string Counter => text.Format("guide.counter", Number, Count);

    /// <summary>The shown step's heading.</summary>
    public string StepTitle => text[Step.TitleKey];

    /// <summary>What to do in the shown step.</summary>
    public string StepText => text[Step.TextKey];

    /// <summary>Whether the shown step has a page to open.</summary>
    public bool HasLink => Step.Link is not null;

    /// <summary>Whether there is a step before the shown one.</summary>
    public bool CanGoBack => Index > 0;

    /// <summary>Whether the shown step is the last one (its button closes the window).</summary>
    public bool IsLast => Index == Count - 1;

    /// <summary>"Next", or "Done" on the last step.</summary>
    public string NextText => IsLast ? text["guide.done"] : text["guide.next"];

    /// <summary>The guide's notes in the current language (shown on every step).</summary>
    public IReadOnlyList<string> Notes => [.. guide.NoteKeys.Select(k => text[k])];

    /// <summary>Whether the guide has notes.</summary>
    public bool HasNotes => guide.NoteKeys.Count > 0;

    /// <summary>Said when the page could not be opened (empty otherwise).</summary>
    [ObservableProperty]
    public partial string Status { get; set; } = string.Empty;

    private IGuideStep Step => guide.Steps[Math.Clamp(Index, 0, Count - 1)];

    /// <summary>Goes to the step before.</summary>
    [RelayCommand(CanExecute = nameof(CanGoBack))]
    public void Back()
    {
        Status = string.Empty;
        Index--;
    }

    /// <summary>Goes to the next step; on the last one closes the window.</summary>
    [RelayCommand]
    public void Next()
    {
        Status = string.Empty;
        if (IsLast)
        {
            Close();
            return;
        }

        Index++;
    }

    /// <summary>Opens the shown step's page in the browser.</summary>
    [RelayCommand]
    public void OpenPage()
    {
        if (Step.Link is not { } link)
        {
            return;
        }

        try
        {
            shell.Open(link);
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            Status = text["guide.no_browser"] + " " + link.AbsoluteUri;
        }
    }

    /// <summary>Closes the window.</summary>
    [RelayCommand]
    public void Close() => CloseRequested?.Invoke(this, EventArgs.Empty);
}
