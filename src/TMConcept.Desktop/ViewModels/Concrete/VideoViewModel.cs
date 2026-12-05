using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Activity;
using TMConcept.Core.Concepts;
using TMConcept.Core.Videos;
using TMConcept.Desktop.Concepts;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Startup;
using TMConcept.Desktop.Videos;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// Concept → video (0.1.13 layout, the developer's request of 11 Nov 2026). On top one folded line with the page's models (video code with
/// its engine, images, narration, and the concept model for edits) and the template. Left: the approved concepts over the detail
/// panel (<see cref="ConceptDetailViewModel"/>): a click opens a concept there, where it can be edited by hand or with AI, taken back from
/// approved or deleted; nothing is added here, and only "Add to queue" on a row queues it. Middle: the queue (↑↓ order, ✕ back to approved);
/// the item being made shows every step with its time and cost, the code call's tokens and what was paid so far
/// (<see cref="ProductionProgressViewModel"/>); a failed item keeps its error with what it paid and can be tried again. Right: the made
/// videos with their thumbnails; a click loads the preview player, with "Open in player", "Open folder" and "Fix the concept, produce
/// again" (the concept comes back approved and opens in the detail panel). Below 1200 px the made videos go under the queue.
/// "Produce in order" first makes the choices ready (licenses, a key asked for when a provider has none, ONE confirmation that lists every
/// download) and saves them for the profile; declined or failed = nothing is made or paid for. The videos are made one by one: before each
/// item the queue is read again, so a removed item is not made, a new one is, and the order follows ↑↓; the models are the profile's
/// choices when the item starts, and so are the video's settings (S1, 28 Nov 2026: the template, chosen per profile, the look, the music and
/// reference — every one a section of the page from DI, <see cref="IVideoChoiceSection"/>; the page never knows one by name). Nothing is
/// produced until a code model and a template are chosen; each video takes its frozen settings as they are stored when the video starts, so
/// a change of a choice or of the template reaches the next video, never the one being made. Cancel stops after the running step.
/// <para>0.1.18 stop rules (<see cref="IVideoQueueRunner"/>): with "Night mode" off (the default at every start) any failed video stops the
/// whole queue (its error on the page, a notification and a red line); with it on (for when nobody is at the computer, a checkbox next to
/// "Produce in order", read at every decision so it can be ticked while the queue runs) a failed video is reported and the next one is made
/// after 10 s, a memory shortfall fails the video instead of asking, and three failures in a row stop the queue. Cancel in the memory
/// question stops the queue in both modes.</para>
/// <para>0.1.88 (big classes 1): the page only orchestrates its parts from DI: <see cref="IVideoModelBar"/>, <see cref="IVideoApprovedList"/>,
/// <see cref="IVideoQueueList"/>, <see cref="IVideoProducedList"/>, <see cref="IVideoEstimate"/>, <see cref="IVideoChecks"/>,
/// <see cref="IVideoLastResult"/> and the queue's run (<see cref="IVideoQueueRun"/>). Members that only pass a part's state on are the
/// page's surface for its callers (tests); the view binds to the parts.</para>
/// </summary>
public sealed partial class VideoViewModel : PageViewModelBase, IVideoRunHost
{
    private readonly ICurrentProfile _session;
    private readonly IConceptBoard _board;
    private readonly IConceptActions _actions;
    private readonly IConceptEvents _events;
    private readonly IVideoChecks _checks;
    private readonly IVideoQueueRun _run;
    private readonly IActivityLog _activity;
    private readonly IAppText _text;
    private readonly ILogger<VideoViewModel> _logger;
    private CancellationTokenSource? _cancel;
    private bool _attached;

    // 0.1.82 (B5): the profile the page read for, and whether a store wrote settings since (read again at the next visit).
    private Guid? _readFor;
    private volatile bool _settingsStale;

    /// <summary>Creates the page with its parts, its detail panel and the shared player.</summary>
    public VideoViewModel(ICurrentProfile session, IConceptBoard board, IConceptActions actions, IConceptEvents events, IVideoModelBar bar,
        IVideoApprovedList approved, IVideoQueueList queue, IVideoProducedList produced, IVideoEstimate estimate, IVideoLastResult last, IVideoChecks checks,
        IVideoQueueRun run, ConceptDetailViewModel detail, PlayerViewModel player, PlanReviewViewModel review, IActivityLog activity, IAppText text,
        ILogger<VideoViewModel> logger, IFrameShapeSwitchViewModel shape)
    {
        Shape = shape;
        _session = session;
        _board = board;
        _actions = actions;
        _events = events;
        _checks = checks;
        _run = run;
        _activity = activity;
        _text = text;
        _logger = logger;
        Bar = bar;
        ApprovedList = approved;
        QueueList = queue;
        ProducedList = produced;
        Estimate = estimate;
        Last = last;
        Player = player;
        Detail = detail;
        Review = review;
        Review.Attach(() => NightMode);
        ItemRun = new VideoItemRun(Review, () => NightMode, Checklist, Last);
        Checklist.Attach(FixGapAsync);
        Checklist.Changed += (_, _) => OnPropertyChanged(nameof(CanProduce));
        ApprovedList.Picked += (_, card) => _ = SafeAsync(() => ChooseAsync(card));
        QueueList.Picked += (_, card) => _ = SafeAsync(() => ChooseAsync(card));
        Detail.Attach(Picker, this);
        Detail.Changed += (_, change) => _ = SafeAsync(() => AfterDetailAsync(change));
        Detail.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ConceptDetailViewModel.AiRunning))
            {
                Working = Busy || Detail.AiRunning;
            }
        };
        ApprovedList.Attach(Detail, card => QueueList.Holds(card.Id)); // plan 0.1.91: the panel follows a direction change (the queue keeps all)
    }

    /// <inheritdoc />
    public override string TitleKey => "nav.video";

    /// <inheritdoc />
    public override int Order => 20;

    /// <summary>"Dikey | Yatay" (plan 0.1.91): the approved and made lists show the chosen direction; the queue makes (and lists) every one.</summary>
    public IFrameShapeSwitchViewModel Shape { get; }

    /// <summary>The models bar: the page's models, the template in the bar and the choices under the model cards.</summary>
    public IVideoModelBar Bar { get; }

    /// <summary>The approved concepts.</summary>
    public IVideoApprovedList ApprovedList { get; }

    /// <summary>The production queue.</summary>
    public IVideoQueueList QueueList { get; }

    /// <summary>The made videos.</summary>
    public IVideoProducedList ProducedList { get; }

    /// <summary>The estimate of the queued videos with the models chosen now.</summary>
    public IVideoEstimate Estimate { get; }

    /// <summary>The last video of this session and the credit its music asks for.</summary>
    public IVideoLastResult Last { get; }

    /// <inheritdoc />
    IVideoItemRun IVideoRunHost.ItemRun => ItemRun;

    /// <summary>The page's parts a video lends while it is made.</summary>
    private IVideoItemRun ItemRun { get; }

    /// <summary>The page's models (the profile's last choices).</summary>
    public StepPickerViewModel Picker => Bar.Picker;

    /// <summary>Whether the model cards are unfolded.</summary>
    public bool ModelsOpen => Bar.ModelsOpen;

    /// <summary>The detail panel under the approved list.</summary>
    public ConceptDetailViewModel Detail { get; }

    /// <summary>The preview player of the chosen made video (shared with the Produced page; one page is shown at a time).</summary>
    public PlayerViewModel Player { get; }

    /// <summary>Approved concepts.</summary>
    public ObservableCollection<ConceptCardViewModel> Approved => ApprovedList.Items;

    /// <summary>The approved row chosen (its concept is in the detail panel).</summary>
    public ConceptCardViewModel? SelectedApproved
    {
        get => ApprovedList.Selected;
        set => ApprovedList.Selected = value;
    }

    /// <summary>The queue.</summary>
    public ObservableCollection<QueueRowViewModel> Queue => QueueList.Rows;

    /// <summary>"Production queue (3)".</summary>
    public string QueueHeader => QueueList.Header;

    /// <summary>The estimate of the queued videos as one tiny line ("≈ 0.40 $–0.90 $").</summary>
    public string QueueEstimate => Estimate.Line;

    /// <summary>The estimate in words (its tooltip).</summary>
    public string QueueEstimateTip => Estimate.Tip;

    /// <summary>The last video of this session: "Last: Theodosian walls · 0.38 $ · 6:12" (or what a failed one paid).</summary>
    public string LastLine => Last.LastLine;

    /// <summary>The credit the last made video's music asks for (empty when nothing asks for credit).</summary>
    public string Attribution => Last.Attribution;

    /// <summary>The yellow attribution note is shown.</summary>
    public bool HasAttribution => Last.HasAttribution;

    /// <summary>The made videos, newest version of each, newest first.</summary>
    public ObservableCollection<VideoRowViewModel> Produced => ProducedList.Items;

    /// <summary>The made video in the preview.</summary>
    public VideoRowViewModel? SelectedProduced
    {
        get => ProducedList.Selected;
        set => ProducedList.Selected = value;
    }

    /// <summary>The queue is being made.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Idle), nameof(CanProduce))]
    public partial bool Busy { get; set; }

    /// <summary>
    /// F10 (0.1.49): the plan preview of the video being made when its template asks for it (the panel shows while it waits; the queue waits
    /// on that video, the page stays free).
    /// </summary>
    public PlanReviewViewModel Review { get; }

    /// <summary>F16 (0.1.49): what is missing before production, by name; a required gap turns "Produce in order" off.</summary>
    public ProductionChecklistViewModel Checklist => _checks.Checklist;

    /// <summary>"Produce in order" can be pressed: nothing is being made and no required gap is open.</summary>
    public bool CanProduce => !Busy && !Checklist.Blocks;

    /// <summary>The queue is not being made.</summary>
    public bool Idle => !Busy;

    /// <summary>
    /// Night mode (not kept: off at every start): a failed video does not stop the queue, 10 s pass between videos, three failures in a row
    /// stop it. It can be changed while the queue runs; every decision reads it then.
    /// </summary>
    [ObservableProperty]
    public partial bool NightMode { get; set; }

    /// <inheritdoc />
    public override async Task ActivateAsync()
    {
        if (!_attached)
        {
            _attached = true;
            _events.Changed += async (sender, change) =>
            {
                // Only approved and queued concepts (0.1.82, B3b); hidden or while the queue runs only marked (0.1.80 B3a, 0.1.82 review).
                if (!ReferenceEquals(sender, this) && change.Concerns(ConceptStatus.Approved, ConceptStatus.Queued) && ReadNowOrMarkStale(hold: Busy))
                {
                    await SafeAsync(ReloadAsync).ConfigureAwait(true);
                }
            };
            _events.SettingsChanged += (_, _) => _settingsStale = true;
            Bar.Attach(AfterChoiceAsync, SafeAsync);
        }

        // Shown (0.1.80, B3a); the shared player has no notes here (the Produced videos page has them).
        Shown = true;
        Player.Notes = null;

        // 0.1.82 (B5): read once per profile, again only after a store wrote settings; the lists only after a change heard while hidden.
        var fresh = _readFor != _session.Profile?.Id || _settingsStale;
        if (!Busy && fresh)
        {
            _readFor = _session.Profile?.Id;
            _settingsStale = false;
            await Bar.LoadAsync().ConfigureAwait(true);
        }
        else
        {
            // Busy or nothing changed: the choices' lists (templates, own music) and the checklist are read again behind the shown page.
            _ = SafeAsync(async () =>
            {
                await Bar.RefreshAsync().ConfigureAwait(true);
                await CheckAsync().ConfigureAwait(true);
            });
        }

        if (fresh || Stale)
        {
            Stale = false;
            await ReloadAsync().ConfigureAwait(true);
            await CheckAsync().ConfigureAwait(true);
        }
    }

    /// <inheritdoc />
    public override async Task ProfileChangedAsync()
    {
        if (!Busy)
        {
            Last.LastLine = string.Empty;
            Checklist.Reset();
            _readFor = _session.Profile?.Id;
            await Detail.LoadAsync(null).ConfigureAwait(true);
            await Bar.LoadAsync().ConfigureAwait(true);
            await ReloadAsync().ConfigureAwait(true);
            await CheckAsync().ConfigureAwait(true);
        }
    }

    /// <inheritdoc />
    public override Task<bool> CanLeaveAsync() => Detail.LeaveAsync();

    /// <inheritdoc />
    public override void Deactivate() => Player.Close();

    /// <inheritdoc />
    public override void CancelWork()
    {
        Cancel();
        Detail.CancelWork();
    }

    /// <summary>Opens <paramref name="card"/> in the detail panel, after asking when unsaved edits would be lost; false when the user stays.</summary>
    public async Task<bool> ChooseAsync(ConceptCardViewModel? card)
    {
        if (ReferenceEquals(card, Detail.Card))
        {
            return true;
        }

        if (!await Detail.LeaveAsync().ConfigureAwait(true))
        {
            Mark(Detail.Card);
            return false;
        }

        await Detail.LoadAsync(card).ConfigureAwait(true);
        Mark(card);
        return true;
    }

    /// <summary>Moves an approved concept into the queue (only this button queues; a click on the row opens the concept).</summary>
    [RelayCommand]
    public async Task EnqueueAsync(ConceptCardViewModel? card)
    {
        if (card is null)
        {
            return;
        }

        if (ProfileOrAsk() is not { } profile)
        {
            return;
        }

        if (ReferenceEquals(card, Detail.Card) && !await Detail.LeaveAsync().ConfigureAwait(true))
        {
            // Unsaved edits of this concept: the user stays with them, so it is not queued (a queued concept cannot be edited).
            return;
        }

        await QueueList.AddAsync(profile.Id, card.Id).ConfigureAwait(true);
        await _board.SetStatusAsync([card.Id], ConceptStatus.Queued, this, CancellationToken.None).ConfigureAwait(true);
        await ReloadAsync().ConfigureAwait(true);
    }

    /// <summary>Moves a queued concept back to the approved list (never the item that is being made).</summary>
    [RelayCommand]
    public async Task DequeueAsync(QueueRowViewModel? row)
    {
        if (row is null || row.Busy || _run.IsRunning(row.Item.Id))
        {
            return;
        }

        await QueueList.RemoveAsync(row).ConfigureAwait(true);
        await _board.SetStatusAsync([row.Item.ConceptId], ConceptStatus.Approved, this, CancellationToken.None).ConfigureAwait(true);
        await ReloadAsync().ConfigureAwait(true);
    }

    /// <summary>Moves a queue row up.</summary>
    [RelayCommand]
    public Task UpAsync(QueueRowViewModel? row) => MoveAsync(row, -1);

    /// <summary>Moves a queue row down.</summary>
    [RelayCommand]
    public Task DownAsync(QueueRowViewModel? row) => MoveAsync(row, 1);

    /// <summary>Makes every queued video in order (<see cref="IVideoQueueRun.AllAsync"/>).</summary>
    [RelayCommand]
    public async Task ProduceAllAsync()
    {
        if (!Busy && ProfileOrAsk() is { } profile)
        {
            var missing = _checks.MissingChoice(Picker);
            await WhileBusyAsync(token => _run.AllAsync(profile.Id, missing, this, token), afterQueue: true,
                () => _logger.LogInformation("Producing the queue was cancelled before an item started")).ConfigureAwait(true);
        }
    }

    /// <summary>Tries one failed row again.</summary>
    [RelayCommand]
    public async Task RetryAsync(QueueRowViewModel? row)
    {
        if (row is null || Busy)
        {
            return;
        }

        if (_checks.MissingChoice(Picker) is { } missing)
        {
            Refuse(missing);
            return;
        }

        await WhileBusyAsync(token => _run.OneAsync(row, this, token), afterQueue: false,
            () => _logger.LogInformation("The retry was cancelled before the item started")).ConfigureAwait(true);
    }

    /// <summary>Stops after the running step.</summary>
    [RelayCommand]
    public void Cancel() => _cancel?.Cancel();

    /// <summary>Opens the chosen made video in the system's player.</summary>
    [RelayCommand]
    public void PlaySystem() => Status = ProducedList.Play() ?? Status;

    /// <summary>Opens the chosen made video's folder.</summary>
    [RelayCommand]
    public void OpenFolder() => Status = ProducedList.OpenFolder() ?? Status;

    /// <summary>
    /// "Fix the concept, produce again": the chosen video's concept goes back to the approved ones and opens in the detail panel, one click
    /// from Edit or Edit with AI; "Add to queue" then makes a new video of it.
    /// </summary>
    [RelayCommand]
    public async Task ProduceAgainAsync()
    {
        if (SelectedProduced is not { } row)
        {
            return;
        }

        var (ok, error) = await _actions.ProduceAgainAsync(row.Video.ConceptId, this).ConfigureAwait(true);
        if (!ok)
        {
            Status = _text[error];
            return;
        }

        Status = string.Empty;
        await ReloadAsync().ConfigureAwait(true);
        await ChooseAsync(Approved.FirstOrDefault(c => c.Id == row.Video.ConceptId)).ConfigureAwait(true);
    }

    /// <summary>The checklist of what is missing before production (<see cref="IVideoChecks.CheckAsync"/>). Never throws.</summary>
    public Task CheckAsync() => _checks.CheckAsync(Picker);

    partial void OnBusyChanged(bool value) => Working = value || Detail.AiRunning;

    partial void OnNightModeChanged(bool value)
    {
        // F10: nobody is at the computer in night mode, so a plan that waits goes on.
        if (value)
        {
            Review.NightModeOn();
        }
    }

    /// <summary>A press that cannot run: the reason on the page's (red) status line and in the activity panel.</summary>
    private void Refuse(string reason)
    {
        Status = reason;
        _activity.Add(ActivityLevel.Warning, reason);
    }

    /// <summary>The selected profile; without one the press is refused and the user is asked to choose one.</summary>
    private Core.Profiles.Profile? ProfileOrAsk()
    {
        if (_session.Profile is null)
        {
            Refuse(_text["profile.needed"]);
            _session.AskForProfile();
        }

        return _session.Profile;
    }

    /// <summary>
    /// Runs <paramref name="work"/> with the page busy and Cancel armed; a cancel before an item started is only logged (nothing was made).
    /// Afterwards the graphics card is freed after a whole queue, and the lists are read again.
    /// </summary>
    private async Task WhileBusyAsync(Func<CancellationToken, Task> work, bool afterQueue, Action cancelled)
    {
        Busy = true;
        using var cancel = new CancellationTokenSource();
        _cancel = cancel;
        try
        {
            await work(cancel.Token).ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
            cancelled();
        }
        finally
        {
            _cancel = null;
            Busy = false;
            if (afterQueue)
            {
                await _run.AfterQueueAsync().ConfigureAwait(true);
            }

            await ReloadAsync().ConfigureAwait(true);
        }
    }

    /// <summary>
    /// A saved choice or a model changed by the user: the estimate and the checklist follow it. The estimate is guarded on its own, so a
    /// failed estimate still leaves the checklist (and CanProduce) current.
    /// </summary>
    private async Task AfterChoiceAsync()
    {
        await SafeAsync(EstimateAsync).ConfigureAwait(true);
        await CheckAsync().ConfigureAwait(true);
    }

    /// <summary>The page's part of fixing a gap: the model cards open for a model or the voice; then the list is checked again.</summary>
    private async Task FixGapAsync(GapRowViewModel row)
    {
        if (row.Gap.Code is ProductionGaps.CodeModel or ProductionGaps.Voice or ProductionGaps.QualityReviewer)
        {
            Bar.ModelsOpen = true;
        }

        await CheckAsync().ConfigureAwait(true);
    }

    /// <summary>The panel took its concept back or deleted it: it left the approved list, and the panel closes (nothing is added here).</summary>
    private async Task AfterDetailAsync(ConceptStatusChange change)
    {
        if (change.Status != ConceptStatus.Approved)
        {
            await Detail.LoadAsync(null).ConfigureAwait(true);
        }

        await ReloadAsync().ConfigureAwait(true);
    }

    /// <summary>The list rows match the panel's concept (or nothing), without opening anything again.</summary>
    private void Mark(ConceptCardViewModel? card)
    {
        ApprovedList.Mark(card);
        QueueList.Mark(card);
    }

    private async Task MoveAsync(QueueRowViewModel? row, int step)
    {
        if (row is not null && _session.Profile is { } profile)
        {
            await QueueList.MoveAsync(profile.Id, row, step).ConfigureAwait(true);
        }
    }

    /// <summary>The estimate of the queued videos with the models chosen now (empty for an empty queue).</summary>
    private Task EstimateAsync() => Estimate.UpdateAsync(_session.Profile, Queue, Picker);

    /// <inheritdoc />
    Task IVideoRunHost.ReloadAsync() => ReloadAsync();

    /// <summary>
    /// Reads the lists, then shows them in one go (no await between, so two reloads cannot mix). A queue row that is still in the queue keeps
    /// its object: the running item keeps its stages and stays locked, a failed one keeps its error. Cards and video rows still listed keep
    /// theirs, so the open concept and the chosen video stay.
    /// </summary>
    private async Task ReloadAsync()
    {
        if (_session.Profile is not { } profile)
        {
            ApprovedList.Apply([], null);
            QueueList.Apply([], []);
            ProducedList.Apply([]);
            await EstimateAsync().ConfigureAwait(true);
            return;
        }

        var approved = await _board.ListAsync(profile.Id, [ConceptStatus.Approved], CancellationToken.None).ConfigureAwait(true);
        var queued = await _board.ListAsync(profile.Id, [ConceptStatus.Queued], CancellationToken.None).ConfigureAwait(true);
        var items = await QueueList.ReadAsync(profile.Id).ConfigureAwait(true);
        var produced = await ProducedList.ReadAsync(profile.Id).ConfigureAwait(true);
        if (_session.Profile?.Id != profile.Id)
        {
            return;
        }

        ApprovedList.Apply(approved, Detail.Card);
        QueueList.Apply(items, queued);
        ProducedList.Apply(produced);
        Mark(Detail.Card);
        if (Detail.Card is { } shown && !Approved.Contains(shown) && !Detail.Unsaved)
        {
            // Queued now: the panel shows it read-only. Produced, taken back or deleted elsewhere: it left the page and the panel closes.
            if (!QueueList.Holds(shown.Id))
            {
                await Detail.LoadAsync(null).ConfigureAwait(true);
            }
            else if (shown.Concept.Status != ConceptStatus.Queued)
            {
                await Detail.LoadAsync(shown).ConfigureAwait(true);
            }
        }

        Badge = Queue.Count == 0 ? string.Empty : Queue.Count.ToString(CultureInfo.InvariantCulture);
        await EstimateAsync().ConfigureAwait(true);
    }

    private async Task SafeAsync(Func<Task> work)
    {
        try
        {
            await work().ConfigureAwait(true);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "The video page could not be updated");
            Status = _text.Format("error.generic", ex.Message);
        }
    }
}
