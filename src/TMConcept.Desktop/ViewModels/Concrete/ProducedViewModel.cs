using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Activity;
using TMConcept.Core.Concepts;
using TMConcept.Core.Media;
using TMConcept.Core.Text;
using TMConcept.Core.Videos;
using TMConcept.Desktop.Dialogs;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Startup;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// 🎞 Produced videos: one row per video (its newest version): thumbnail (the first frame that is not black), title, date, length, cost and
/// warning badges (a file deleted from outside shows "file missing"). The details show the versions of the video (v1, v2…; choose one to
/// watch it, delete one); the in-app player (a chosen video does not start by itself) with "open in the system player" beside it; the
/// whole narration scene by scene, the whole concept text, settings and cost per step; "New version" (a new voice for an edited narration
/// rendered here with the same code, or new code for another engine: <see cref="VersionEditorViewModel"/>); open the folder; produce
/// again (the concept goes back to the approved list of the video page; the new video is a new row); delete the version (0.1.28: for good
/// with its files, after a confirmation that shows the size). A chosen version whose thumbnail file is missing gets it made again in the background (the
/// same rule: the first frame that is not black), so the player and the list do not show a black area.
/// </summary>
public sealed partial class ProducedViewModel(ICurrentProfile session, IVideoStore videos, Videos.IVideoRows rows, Videos.IVideoFiles files,
    Core.Deletion.IVideoDeletion deletion, IConfirmDialog confirm, IConceptEvents events, Concepts.IConceptActions actions, IActivityLog activity, PlayerViewModel player,
    IMediaTools media, IAppText text, VersionEditorViewModel editor, TimeNotesViewModel notes, Videos.IVideoDetails about, ILogger<ProducedViewModel> logger,
    Shapes.IShapeFilter shapes, IFrameShapeSwitchViewModel shape, ICoverPanelViewModel cover)
    : PageViewModelBase
{
    private readonly List<VideoRowViewModel> _all = [];
    private Guid? _select;
    private readonly HashSet<Guid> _thumbnailing = [];
    private bool _attached;

    /// <inheritdoc />
    public override string TitleKey => "nav.produced";

    /// <inheritdoc />
    public override int Order => 30;

    /// <summary>The "Dikey | Yatay" switch on top of the page (plan 0.1.91): the list shows the videos of the chosen direction.</summary>
    public IFrameShapeSwitchViewModel Shape { get; } = shape;

    /// <summary>Videos (filtered by the search and the chosen direction): the newest version of each.</summary>
    public ObservableCollection<VideoRowViewModel> Items { get; } = [];

    /// <summary>The versions of the selected video, oldest first.</summary>
    public ObservableCollection<VideoRowViewModel> Versions { get; } = [];

    /// <summary>The version shown (the player, the texts, the details, the start of a new version).</summary>
    [ObservableProperty]
    public partial VideoRowViewModel? SelectedVersion { get; set; }

    /// <summary>"New version": a new voice or another engine for the shown version.</summary>
    public VersionEditorViewModel Editor { get; } = editor;

    /// <summary>F16 (0.1.49): the notes on the shown version under the player, and "Fix" (a new version where only the noted scenes change).</summary>
    public TimeNotesViewModel Notes { get; } = notes;

    /// <summary>Plan 0.1.94: the shown version's cover (preview, open, show in folder, make it again).</summary>
    public ICoverPanelViewModel Cover { get; } = cover;

    /// <summary>Search.</summary>
    [ObservableProperty]
    public partial string Search { get; set; } = string.Empty;

    /// <summary>
    /// What the empty list says (empty when it shows videos). Group audit "yön": when every video of the profile is of the other direction,
    /// the list says so instead of standing blank under a tab that counts them.
    /// </summary>
    [ObservableProperty]
    public partial string EmptyText { get; set; } = string.Empty;

    /// <summary>Selected video.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    public partial VideoRowViewModel? Selected { get; set; }

    /// <summary>Whether a video is selected.</summary>
    public bool HasSelection => Selected is not null;

    /// <summary>Details of the selected video.</summary>
    [ObservableProperty]
    public partial string Details { get; set; } = string.Empty;

    /// <summary>The concept the selected video was made from (title, summary, the whole script) and the code prompt version.</summary>
    [ObservableProperty]
    public partial string ConceptText { get; set; } = string.Empty;

    /// <summary>
    /// The narration of the selected video, scene by scene and complete (from its version folder: <c>source/input.json</c>, the timing and
    /// texts it was rendered with).
    /// </summary>
    public ObservableCollection<SceneText> Scenes { get; } = [];

    /// <summary>Why there are no scenes to show (empty when there are).</summary>
    [ObservableProperty]
    public partial string ScenesNote { get; set; } = string.Empty;

    /// <summary>The player.</summary>
    public PlayerViewModel Player { get; } = player;

    /// <inheritdoc />
    public override void Deactivate() => Player.Close();

    /// <summary>The background thumbnail work of the chosen video (tests wait for it); a finished task when there is none.</summary>
    internal Task ThumbnailWork { get; private set; } = Task.CompletedTask;

    /// <inheritdoc />
    public override Task ActivateAsync()
    {
        // Shown (0.1.80, B3a); the shared player shows this page's notes (the video page clears them).
        Shown = true;
        Player.Notes = Notes;
        if (!_attached)
        {
            _attached = true;
            Editor.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(VersionEditorViewModel.Busy))
                {
                    UpdateWorking();
                }
            };
            Cover.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(ICoverPanelViewModel.Busy))
                {
                    UpdateWorking();
                }
            };
            Notes.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(TimeNotesViewModel.Busy))
                {
                    UpdateWorking();

                    // Another version chosen while a fixed one was made: its notes are read now (a busy list is not reloaded).
                    if (!Notes.Busy && SelectedVersion?.Video.Id != Notes.VersionId)
                    {
                        NotesWork = NotesAsync(SelectedVersion);
                    }
                }
            };
            Notes.Made += async (_, record) =>
            {
                _select = record.Id;
                await ReloadLoggedAsync(always: true).ConfigureAwait(true);
            };
            Editor.Made += async (_, record) =>
            {
                _select = record.Id;
                await ReloadLoggedAsync(always: true).ConfigureAwait(true);
            };

            // A video made, produced again or deleted with its concept (0.1.82, B3b): read now when shown, else only marked (0.1.80, B3a).
            events.Changed += async (_, change) => await (change.Concerns(ConceptStatus.Produced) || change.Deleted ? ReloadLoggedAsync(always: false) : Task.CompletedTask).ConfigureAwait(true);

            // Plan 0.1.91: another direction chosen (on any page): the list shows it from what was read (nothing is read again).
            shapes.Changed += (_, _) =>
            {
                // The same video stays chosen when it has a version of the chosen direction (its newest of it), else nothing is chosen.
                Filter();
                if (Selected is { } shown && !Items.Contains(shown))
                {
                    Selected = Items.FirstOrDefault(r => r.GroupKey == shown.GroupKey);
                }
            };
        }

        return ReloadAsync();
    }

    private async Task ReloadLoggedAsync(bool always)
    {
        try
        {
            if (always || ReadNowOrMarkStale())
            {
                await ReloadAsync().ConfigureAwait(true);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "The video list could not be reloaded");
        }
    }

    /// <inheritdoc />
    public override Task ProfileChangedAsync() => ReloadAsync();

    /// <inheritdoc />
    public override void CancelWork()
    {
        Editor.Cancel();
        Cover.Cancel();
    }

    /// <summary>Opens the selected video in the system's player.</summary>
    [RelayCommand]
    public void Play()
    {
        if ((SelectedVersion ?? Selected) is { } row)
        {
            Status = files.Play(row);
        }
    }

    /// <summary>Puts the concept of the selected video back on the video page (approved), so it can be made again.</summary>
    [RelayCommand]
    public async Task ProduceAgainAsync()
    {
        if (Selected is not { } row)
        {
            return;
        }

        try
        {
            var (ok, error) = await actions.ProduceAgainAsync(row.Video.ConceptId, this).ConfigureAwait(true);
            Status = ok ? text.Format("produced.again.done", row.Title) : text[error];
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "The concept could not be put back for production");
            Status = text.Format("error.generic", ex.Message);
        }
    }

    /// <summary>Opens the video folder.</summary>
    [RelayCommand]
    public void OpenFolder()
    {
        if ((SelectedVersion ?? Selected) is { } row)
        {
            Status = files.OpenFolder(row);
        }
    }

    /// <summary>
    /// Deletes the shown version for good after a confirmation that shows its size (0.1.28: its folder always goes, and its concept's folder
    /// when it was the last version; the other versions stay). The player lets go of the file first. A folder that cannot be removed keeps the
    /// record and the reason is shown. While work runs (a new version being made from a version, a video queue) nothing is deleted: the
    /// running work may read the files of the version (checked before the confirmation and again after it).
    /// </summary>
    [RelayCommand]
    public async Task DeleteAsync()
    {
        if ((SelectedVersion ?? Selected) is not { } row || RefuseWhileWorking())
        {
            return;
        }

        try
        {
            var plan = await deletion.PlanAsync([row.Video.Id], CancellationToken.None).ConfigureAwait(true);
            var size = Localization.ByteSizeText.Of(plan.Bytes, text.Culture);
            var answer = await confirm.AskAsync(text["produced.delete.title"], text.Format("produced.delete.message", row.Title, size), text["common.delete"],
                danger: true).ConfigureAwait(true);
            if (!answer.Confirmed || RefuseWhileWorking())
            {
                return;
            }

            if (ReferenceEquals(SelectedVersion, row) || ReferenceEquals(Selected, row))
            {
                // The player holds the file open on Windows: it lets go before the folder is deleted.
                Player.Unload();
            }

            var result = await deletion.DeleteAsync([row.Video.Id], CancellationToken.None).ConfigureAwait(true);
            if (!result.Complete)
            {
                var reason = result.Failed[0].Reason;
                logger.LogError(LogEvents.OnScreen, "The video could not be deleted; its record stays");
                Status = text.Format("produced.delete_failed", reason);
                activity.Add(ActivityLevel.Error, Status);
                await ReloadAsync().ConfigureAwait(true);
                return;
            }

            // Another version of the same video stays shown (the newest that is left).
            _select = Versions.LastOrDefault(v => !ReferenceEquals(v, row))?.Video.Id;
            var freed = Localization.ByteSizeText.Of(result.Freed, text.Culture);
            activity.Add(ActivityLevel.Info, text.Format("produced.deleted", row.Title, freed), text.Format("produced.deleted", ActivityPlaceholders.Title, freed));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "The video could not be deleted");
            Status = text.Format("produced.delete_failed", ex.Message);
            activity.Add(ActivityLevel.Error, Status);
        }

        await ReloadAsync().ConfigureAwait(true);
    }

    /// <summary>The page works while a new version, a fixed version or a cover is made (one place for every busy part).</summary>
    private void UpdateWorking() => Working = Editor.Busy || Notes.Busy || Cover.Busy;

    /// <summary>Whether a delete must wait: a new version or a video queue is running (the status says so).</summary>
    private bool RefuseWhileWorking()
    {
        if (!session.WorkRunning && !Editor.Busy && !Cover.Busy)
        {
            return false;
        }

        Status = text["produced.delete.busy"];
        return true;
    }

    partial void OnSearchChanged(string value) => Filter();

    partial void OnSelectedChanged(VideoRowViewModel? value)
    {
        Versions.Clear();
        if (value is not null)
        {
            foreach (var version in _all.Where(r => r.GroupKey == value.GroupKey).OrderBy(r => r.Version ?? 0))
            {
                Versions.Add(version);
            }
        }

        SelectedVersion = value;
    }

    partial void OnSelectedVersionChanged(VideoRowViewModel? value)
    {
        Details = string.Empty;
        ConceptText = string.Empty;
        Status = string.Empty;
        Scenes.Clear();
        ScenesNote = string.Empty;
        Cover.Show(value);
        if (value is null)
        {
            Player.Unload();
            NotesWork = NotesAsync(null);
            return;
        }

        Player.Load(value.File, value.Thumbnail, value.Video.Width, value.Video.Height, value.Video.Fps, value.Video.DurationMs);
        ThumbnailWork = ThumbnailAgainAsync(value);
        _ = DetailsAsync(value);
        _ = EditorAsync(value);
        NotesWork = NotesAsync(value);
    }

    /// <summary>The notes of the shown version being read (tests wait for it).</summary>
    internal Task NotesWork { get; private set; } = Task.CompletedTask;

    /// <summary>The notes start from the shown version (not while a fixed version is made).</summary>
    private async Task NotesAsync(VideoRowViewModel? version)
    {
        if (Notes.Busy)
        {
            return;
        }

        try
        {
            await Notes.LoadAsync(version?.Video, session.Profile).ConfigureAwait(true);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "The notes of a version could not be loaded");
        }
    }

    /// <summary>The new-version editor starts from the shown version (not while it makes one).</summary>
    private async Task EditorAsync(VideoRowViewModel? version)
    {
        if (Editor.Busy)
        {
            return;
        }

        try
        {
            await Editor.LoadAsync(version?.Video, session.Profile).ConfigureAwait(true);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "The new-version editor could not be loaded");
        }
    }

    /// <summary>
    /// The video is there but its thumbnail file is not: it is made again (ffmpeg, in the background), saved on the record and shown in the
    /// list and the player. A failure is logged and the area stays empty; nothing is thrown.
    /// </summary>
    private async Task ThumbnailAgainAsync(VideoRowViewModel row)
    {
        if (row.Missing || row.HasThumbnailFile || !_thumbnailing.Add(row.Video.Id))
        {
            return;
        }

        try
        {
            var name = row.Video.ThumbnailName.Length > 0 ? row.Video.ThumbnailName : VideoFolders.ThumbnailFile;
            var jpeg = Path.Combine(row.Folder, name);
            logger.LogInformation("A video's thumbnail is missing; making it again");
            var made = await Task.Run(() => media.ThumbnailAsync(row.File, jpeg, CancellationToken.None)).ConfigureAwait(true);
            if (!made)
            {
                // The reason (ffmpeg's error, or no frame that is not black) is logged by the media tools just before.
                logger.LogWarning("The thumbnail could not be made again");
                return;
            }

            if (row.Video.ThumbnailName != name)
            {
                await videos.SetThumbnailAsync(row.Video.Id, name, CancellationToken.None).ConfigureAwait(true);
                row.Video.ThumbnailName = name;
            }

            row.RefreshThumbnail();
            if (ReferenceEquals(SelectedVersion, row))
            {
                Player.Poster = row.Thumbnail;
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // ffmpeg missing (ToolInstallException), a file or database error: logged with its cause, the page goes on.
            logger.LogError(ex, "The thumbnail could not be made again");
        }
        finally
        {
            _thumbnailing.Remove(row.Video.Id);
        }
    }

    /// <summary>The shown version's details, concept text and scenes (<see cref="Videos.IVideoDetails"/>), shown while it is still the chosen one.</summary>
    private async Task DetailsAsync(VideoRowViewModel row)
    {
        try
        {
            var (details, prompt, scenes) = await about.ReadAsync(row).ConfigureAwait(true);
            if (ReferenceEquals(SelectedVersion, row))
            {
                Details = details;
                ConceptText = prompt;
                Scenes.Clear();
                foreach (var scene in scenes)
                {
                    Scenes.Add(scene);
                }

                ScenesNote = scenes.Count > 0 ? string.Empty : text["produced.scenes.none"];
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Video details could not be read");
            Status = text.Format("error.generic", ex.Message);
        }
    }

    /// <summary>
    /// Reloads the list; the selected video and version stay selected (a video finishing in the background reloads this page), a new
    /// version just made is selected.
    /// </summary>
    private async Task ReloadAsync()
    {
        var selected = _select ?? SelectedVersion?.Video.Id ?? Selected?.Video.Id;
        _select = null;
        var profile = session.Profile;
        var list = profile is null ? [] : await rows.ListAsync(profile.Id, _all, CancellationToken.None).ConfigureAwait(true);
        if (session.Profile?.Id != profile?.Id)
        {
            return;
        }

        _all.Clear();
        _all.AddRange(list);

        var count = _all.Select(r => r.GroupKey).Distinct(StringComparer.Ordinal).Count();
        Badge = count == 0 ? string.Empty : count.ToString(CultureInfo.InvariantCulture);
        Filter();
        var version = _all.FirstOrDefault(r => r.Video.Id == selected);
        var again = version is null ? null : Items.FirstOrDefault(r => r.GroupKey == version.GroupKey);
        if (!ReferenceEquals(again, Selected))
        {
            Selected = again;
        }
        else if (again is not null)
        {
            // The same video: its versions may have changed (one added or deleted).
            OnSelectedChanged(again);
        }

        if (version is not null && Versions.Contains(version) && !ReferenceEquals(SelectedVersion, version))
        {
            SelectedVersion = version;
        }
    }

    /// <summary>
    /// The newest version of each video among its versions of the chosen direction (plan 0.1.91 review: filtered before the newest is taken,
    /// so a video whose newest version is of the other direction still shows its newest of this one; the store lists newest first), filtered
    /// by the search.
    /// </summary>
    private void Filter()
    {
        var search = TurkishFold.Fold(Search);
        var shown = _all.Where(r => shapes.Shows(r.Video)).ToList();
        Collections.CollectionSync.Apply(Items, Videos.VideoRows.Latest(shown)
            .Where(r => search.Length == 0 || TurkishFold.Fold(r.Title).Contains(search, StringComparison.Ordinal)).ToList());
        EmptyText = Items.Count > 0 ? string.Empty
            : _all.Count == 0 ? text["video.produced.empty"]
            : shown.Count == 0 ? text["produced.empty.direction"]
            : text["produced.empty.search"];
    }
}
