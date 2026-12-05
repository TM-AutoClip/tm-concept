using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Activity;
using TMConcept.Core.Covers;
using TMConcept.Core.Models;
using TMConcept.Core.Paths;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Profiles;
using TMConcept.Core.Providers;
using TMConcept.Core.Videos;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Os;
using TMConcept.Desktop.Startup;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// <see cref="ICoverPanelViewModel"/>: "Kapağı yeniden üret" first asks whether both cover models are chosen for the version's direction
/// (<see cref="ICoverRemaker.ReadyAsync"/>), then makes them ready the way a new version does (a picker of its own over the version's
/// direction: install, key and licence in their dialogs), then makes the cover. A model that is not ready and a provider's refusal are said in
/// the app's words (as the queue and the documents say them), with what the cover paid.
/// </summary>
public sealed partial class CoverPanelViewModel(ICoverRemaker remaker, ICurrentProfile session, IShellLauncher shell, IAppPaths paths, IAppText text,
    IActivityLog activity, ILogger<CoverPanelViewModel> logger, IStepModelPicker picker, IChoiceScopes scopes) : ViewModelBase, ICoverPanelViewModel
{
    /// <summary>The steps a cover needs, both chosen.</summary>
    private static readonly IReadOnlyList<string> Steps = [PipelineSteps.CoverText, PipelineSteps.CoverImage];

    private VideoRowViewModel? _row;
    private CancellationTokenSource? _cancel;

    /// <inheritdoc />
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasCover))]
    public partial string Preview { get; private set; } = string.Empty;

    /// <inheritdoc />
    public bool HasCover => Preview.Length > 0;

    /// <inheritdoc />
    [ObservableProperty]
    public partial string State { get; private set; } = string.Empty;

    /// <inheritdoc />
    [ObservableProperty]
    public partial bool Busy { get; private set; }

    /// <inheritdoc />
    [ObservableProperty]
    public partial string Status { get; private set; } = string.Empty;

    /// <summary>The running "make again" (tests wait for it); a finished task when none runs.</summary>
    internal Task Work { get; private set; } = Task.CompletedTask;

    /// <inheritdoc />
    IRelayCommand ICoverPanelViewModel.OpenCommand => OpenCommand;

    /// <inheritdoc />
    IRelayCommand ICoverPanelViewModel.RevealCommand => RevealCommand;

    /// <inheritdoc />
    IAsyncRelayCommand ICoverPanelViewModel.RemakeCommand => RemakeCommand;

    /// <inheritdoc />
    IRelayCommand ICoverPanelViewModel.CancelCommand => CancelMakeCommand;

    /// <inheritdoc />
    public void Show(VideoRowViewModel? row)
    {
        _row = row;
        Status = string.Empty;
        Refresh();
    }

    /// <inheritdoc />
    public void Cancel() => _cancel?.Cancel();

    /// <summary>
    /// The panel's cancel button (group audit "kapak": a cover made again with a local picture model can take minutes, and the page's only
    /// other way to stop it was closing the window).
    /// </summary>
    [RelayCommand]
    private void CancelMake() => Cancel();

    /// <summary>Opens the cover in the system's picture viewer.</summary>
    [RelayCommand]
    private void Open() => Launch(shell.OpenPath);

    /// <summary>Shows the cover in the file manager.</summary>
    [RelayCommand]
    private void Reveal() => Launch(shell.Reveal);

    /// <summary>
    /// Makes the shown version's cover again. Refused while other work runs (the queue or a new version may hold the graphics card: the
    /// cover's text model frees it). The old cover goes for good only once the new one exists; a failure keeps it and says why.
    /// </summary>
    [RelayCommand]
    private Task RemakeAsync()
    {
        if (_row is not { } row || Busy)
        {
            return Task.CompletedTask;
        }

        if (session.WorkRunning || session.Profile is not { } profile)
        {
            Status = text[session.Profile is null ? "produced.cover.no_profile" : "produced.cover.busy"];
            return Task.CompletedTask;
        }

        Work = MakeAsync(profile, row);
        return Work;
    }

    private async Task MakeAsync(IProfile profile, VideoRowViewModel row)
    {
        Busy = true;
        Status = text["produced.cover.working"];
        using var cancel = new CancellationTokenSource();
        _cancel = cancel;
        var video = row.Video;
        var before = video.TotalUsd;
        try
        {
            Status = await RemakeAsync(profile, row, cancel.Token).ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
            Status = Paid(text["produced.cover.canceled"], video.TotalUsd - before);
        }
        catch (ModelNotReadyException ex)
        {
            // Not ready after all (a key removed meanwhile, a local model gone): the page's own words, never the exception's.
            logger.LogWarning(ex, "The cover could not be made again: the {Step} step has no {Missing}", ex.Step, ex.MissingName);
            Failed(ex.Missing == MissingReason.Key ? text.Format("concepts.no_key", picker.Choice(ex.Step)?.Provider ?? string.Empty) : text["produced.cover.no_models"],
                video.TotalUsd - before);
        }
        catch (ProviderException ex)
        {
            logger.LogError(ex, "The cover could not be made again ({Code}); the old one stays", ex.Code);
            Failed(ProviderErrors.Text(text, ex.Code), video.TotalUsd - before);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The picture, the disk: the old cover stays, the reason is shown and logged.
            logger.LogError(ex, "The cover could not be made again; the old one stays");
            Failed(ex.Message, video.TotalUsd - before);
        }
        finally
        {
            _cancel = null;
            Busy = false;
            if (ReferenceEquals(_row, row))
            {
                Refresh();
            }
        }
    }

    /// <summary>The ready check, the models made ready, the cover: what the status line says after it.</summary>
    private async Task<string> RemakeAsync(IProfile profile, VideoRowViewModel row, CancellationToken cancellationToken)
    {
        var video = row.Video;
        if (!await remaker.ReadyAsync(profile, video, cancellationToken).ConfigureAwait(true))
        {
            return text["produced.cover.no_models"];
        }

        await picker.LoadAsync(scopes.Of(profile, video), profile.ContentLanguage, Steps).ConfigureAwait(true);
        if (!await picker.PrepareAsync(Steps, "install.purpose.cover", cancellationToken).ConfigureAwait(true))
        {
            return picker.Status.Length > 0 ? picker.Status : text["install.cancelled"];
        }

        var before = video.TotalUsd;
        if (!await Task.Run(() => remaker.RemakeAsync(profile, video, null, cancellationToken), cancellationToken).ConfigureAwait(true))
        {
            return text["produced.cover.no_models"];
        }

        activity.Add(ActivityLevel.Info, text.Format("produced.cover.done.activity", row.Title),
            text.Format("produced.cover.done.activity", ActivityPlaceholders.Title));
        return Paid(text["produced.cover.done"], video.TotalUsd - before);
    }

    /// <summary>A failure: the old cover stays; the reason and what was paid go to the status line and the activity panel.</summary>
    private void Failed(string reason, decimal paid)
    {
        Status = Paid(text.Format("produced.cover.failed_now", reason), paid);
        activity.Add(ActivityLevel.Error, Status);
    }

    /// <summary><paramref name="line"/> with what the cover paid (nothing added when it paid nothing).</summary>
    private string Paid(string line, decimal paid) => paid > 0 ? line + " " + text.Format("cost.exact", text.Usd(paid)) : line;

    /// <summary>The preview and the state line from the shown version's record (the preview is set anew, so a remade cover is read again).</summary>
    private void Refresh()
    {
        var video = _row?.Video;
        var file = video is { CoverState: CoverState.Made, CoverPath.Length: > 0 } ? LibraryPaths.Resolve(paths.LibraryDirectory, video.CoverPath) : string.Empty;
        var exists = file.Length > 0 && File.Exists(file);
        Preview = string.Empty;
        Preview = exists ? file : string.Empty;
        State = video is null || exists ? string.Empty : text[StateKey(video.CoverState)];
    }

    /// <summary>The words of a version without a cover file: none asked for, could not be made, or its file is gone.</summary>
    private static string StateKey(CoverState state) => "produced.cover.state." + state.ToString().ToLowerInvariant();

    private void Launch(Action<string> open)
    {
        if (!HasCover)
        {
            return;
        }

        try
        {
            open(Preview);
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            logger.LogWarning(ex, "Could not open the cover");
            Status = text.Format("error.generic", ex.Message);
        }
    }
}
