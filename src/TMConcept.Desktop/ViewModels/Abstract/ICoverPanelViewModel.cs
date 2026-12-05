using CommunityToolkit.Mvvm.Input;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// The cover of the shown version on the Produced page (plan 0.1.94): its preview, "open" and "show in folder", "Kapağı yeniden üret" (the cover
/// alone is made again with the version's direction's cover models; a new version of the video never makes its cover by itself) and one line
/// that some platforms take a custom cover only from a phone-verified channel. Nothing is made while other work runs (a video queue, a new
/// version: the graphics card does one job at a time).
/// </summary>
public interface ICoverPanelViewModel : IViewModel
{
    /// <summary>The cover file of the shown version; empty when it has none (or its file is gone).</summary>
    string Preview { get; }

    /// <summary>The shown version has a cover file.</summary>
    bool HasCover { get; }

    /// <summary>What the panel says about the cover (none asked for, could not be made, file gone); empty when it is shown.</summary>
    string State { get; }

    /// <summary>The cover is being made again (the panel says so and shows its cancel button).</summary>
    bool Busy { get; }

    /// <summary>While <see cref="Busy"/>: that the cover is being made; afterwards the outcome of the last "make again" (or why it did not start).</summary>
    string Status { get; }

    /// <summary>Opens the cover in the system's picture viewer.</summary>
    IRelayCommand OpenCommand { get; }

    /// <summary>Shows the cover in the file manager.</summary>
    IRelayCommand RevealCommand { get; }

    /// <summary>Makes the cover of the shown version again.</summary>
    IAsyncRelayCommand RemakeCommand { get; }

    /// <summary>Stops the running "make again" (the panel's own cancel button; the old cover stays).</summary>
    IRelayCommand CancelCommand { get; }

    /// <summary>Shows the cover of <paramref name="row"/> (null: nothing shown).</summary>
    void Show(VideoRowViewModel? row);

    /// <summary>Stops a running "make again" (the page's cancel).</summary>
    void Cancel();
}
