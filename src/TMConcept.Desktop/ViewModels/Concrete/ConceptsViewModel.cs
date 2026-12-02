using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using TMConcept.Core.AppOllama;
using TMConcept.Core.Concepts;
using TMConcept.Core.Diagnostics;
using TMConcept.Core.Endpoints;
using TMConcept.Core.Text;
using TMConcept.Desktop.Concepts;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Startup;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// Concepts (0.1.13 layout, the developer's request of 11 Nov 2026). On top, one bar shared by the whole page: the models and the
/// fine-tuning as folded one-line summaries, and the word check (<see cref="ConceptSettingsViewModel"/>). Below it three separate sections
/// side by side (0.1.21: three independent sources of concepts, used in any order), each with its own button, estimate, status and Cancel:
/// A "Generate from suggested topics" (<see cref="TopicSectionViewModel"/>), B "Generate from an idea" (<see cref="IdeaSectionViewModel"/>)
/// and C "From documents" (<see cref="DocumentSectionViewModel"/>, with "Belgelerim" as a panel over the page); one paid call runs at a time
/// (<see cref="ConceptRunner"/>). Whatever any of them writes is ADDED to one list, switched between "New" and "Approved" (approved ones can be searched); every row has Approve
/// (or Unapprove) and Delete, and the keys A, D (or Delete) and ↑↓ work on the list. A click opens the concept in the detail panel next to
/// the list (<see cref="ConceptDetailViewModel"/>), never under its row; leaving a concept with unsaved edits asks first (also for another
/// tab or profile; a row's Approve, Unapprove or Delete on that concept too). After a row's Unapprove or Delete on the open concept the
/// panel moves to the next one, so D goes through the list; an action on another row leaves the panel where it is. An approval (a row, the
/// key A or the panel, 0.1.40) shows "Approved" at once with the approved concept chosen. Both lists keep the store's order,
/// the highest number (the newest) first, while batches arrive and after a reload alike.
/// </summary>
public sealed partial class ConceptsViewModel : PageViewModelBase
{
    private readonly ICurrentProfile _session;
    private readonly Core.Scenes.ISceneFormat _format;
    private readonly IConceptActions _actions;
    private readonly IConceptEvents _events;
    private readonly IAppText _text;
    private readonly ILogger<ConceptsViewModel> _logger;
    private readonly IStepTimer _timer;
    private readonly List<ConceptCardViewModel> _approved = [];
    private bool _attached;
    private bool _loadedOnce;
    private bool _choosing;

    // What the page read and keeps (0.1.40, "program hantal"): the model bar was read for this profile (null = not yet, or settings
    // changed since), the list belongs to this profile (a concept changed elsewhere while the page was hidden: Stale).
    private Guid? _settingsProfile;
    private volatile bool _settingsRead;
    private Guid? _listProfile;
    private bool _listRead;

    /// <summary>Creates the page with its bar, its four sections, its runner and its detail panel.</summary>
    public ConceptsViewModel(ICurrentProfile session, IConceptActions actions, IConceptEvents events, IAppText text,
        ConceptSettingsViewModel settings, IConceptRunner runner, TopicSectionViewModel topics, IdeaSectionViewModel ideas, DocumentSectionViewModel documents,
        ResearchSectionViewModel research, ConceptDetailViewModel detail, IStepTimer timer, ILogger<ConceptsViewModel> logger,
        IEndpointRegistry endpoints, IAppModelRegistry appModels, Core.Scenes.ISceneFormat format)
    {
        _format = format;
        ArgumentNullException.ThrowIfNull(endpoints);
        ArgumentNullException.ThrowIfNull(appModels);
        _timer = timer;

        // A server or a model of the app's Ollama added or removed (anywhere, also in the background): the model bar is read again at
        // the next visit.
        endpoints.Changed += (_, _) => _settingsRead = false;
        appModels.Changed += (_, _) => _settingsRead = false;
        _session = session;
        _actions = actions;
        _events = events;
        _text = text;
        _logger = logger;
        Settings = settings;
        Runner = runner;
        Topics = topics;
        Ideas = ideas;
        Documents = documents;
        Research = research;
        Detail = detail;
        Runner.Attach(Settings);
        Topics.Attach(Runner);
        Ideas.Attach(Runner);
        Documents.Attach(Runner);
        Documents.AttachLibrary();
        Research.Attach(Runner);
        Research.AttachLibrary(Documents.Library);
        Research.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ResearchSectionViewModel.Searching))
            {
                UpdateWorking();
            }
        };
        Documents.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(DocumentSectionViewModel.Finding))
            {
                UpdateWorking();
            }
        };
        Documents.Library.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(DocumentLibraryViewModel.Busy))
            {
                UpdateWorking();
            }
        };
        Detail.Attach(Settings.Picker, this);
        Runner.BatchSaved += (_, batch) => AddNew(batch.Accepted);
        Runner.Finished += (_, _) => _ = SafeAsync(ReloadAsync);
        Runner.Changed += (_, _) => UpdateWorking();
        Topics.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(TopicSectionViewModel.Suggesting))
            {
                UpdateWorking();
            }
        };
        Detail.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ConceptDetailViewModel.AiRunning))
            {
                UpdateWorking();
            }
        };
        Detail.Changed += (_, change) =>
        {
            Move(change.Card, change.Status, selectNext: false);
            if (change.Status == ConceptStatus.Approved)
            {
                _ = SafeAsync(() => ShowApprovedAsync(change.Card));
            }
        };
    }

    /// <inheritdoc />
    public override string TitleKey => "nav.concepts";

    /// <inheritdoc />
    public override int Order => 10;

    /// <summary>The bar: models, fine-tuning, word check.</summary>
    public ConceptSettingsViewModel Settings { get; }

    /// <summary>The page's one paid call at a time.</summary>
    public IConceptRunner Runner { get; }

    /// <summary>Section A: from suggested topics.</summary>
    public TopicSectionViewModel Topics { get; }

    /// <summary>Section B: from an idea.</summary>
    public IdeaSectionViewModel Ideas { get; }

    /// <summary>Section C: from the profile's documents.</summary>
    public DocumentSectionViewModel Documents { get; }

    /// <summary>Section D: from the app's own research (0.1.22).</summary>
    public ResearchSectionViewModel Research { get; }

    /// <summary>The detail panel.</summary>
    public ConceptDetailViewModel Detail { get; }

    /// <summary>New concepts, the newest first.</summary>
    public ObservableCollection<ConceptCardViewModel> NewConcepts { get; } = [];

    /// <summary>Approved concepts, the newest first (filtered by the search).</summary>
    public ObservableCollection<ConceptCardViewModel> Approved { get; } = [];

    /// <summary>"New (14)".</summary>
    [ObservableProperty]
    public partial string NewHeader { get; set; } = string.Empty;

    /// <summary>"Approved (38)".</summary>
    [ObservableProperty]
    public partial string ApprovedHeader { get; set; } = string.Empty;

    /// <summary>The list shows the approved concepts (otherwise the new ones).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowNew), nameof(EmptyText), nameof(KeysText))]
    public partial bool ShowApproved { get; set; }

    /// <summary>What the keys do on the shown list (A approves a new concept, takes an approved one back).</summary>
    public string KeysText => _text[ShowApproved ? "concepts.list.keys_approved" : "concepts.list.keys"];

    /// <summary>What the empty list says (empty when the shown list has concepts).</summary>
    public string EmptyText => ShowApproved
        ? Approved.Count == 0 ? _text["concepts.list.empty_approved"] : string.Empty
        : NewConcepts.Count == 0 ? _text["concepts.list.empty_new"] : string.Empty;

    /// <summary>The list shows the new concepts.</summary>
    public bool ShowNew => !ShowApproved;

    /// <summary>Search in the approved list.</summary>
    [ObservableProperty]
    public partial string Search { get; set; } = string.Empty;

    /// <summary>The row chosen in the new list.</summary>
    [ObservableProperty]
    public partial ConceptCardViewModel? SelectedNew { get; set; }

    /// <summary>The row chosen in the approved list.</summary>
    [ObservableProperty]
    public partial ConceptCardViewModel? SelectedApproved { get; set; }

    /// <summary>Shows the new concepts.</summary>
    [RelayCommand]
    public void ShowNewList() => SetList(approved: false);

    /// <summary>Shows the approved concepts.</summary>
    [RelayCommand]
    public void ShowApprovedList() => SetList(approved: true);

    /// <summary>Approves a new concept (row button, key A): shown in "Approved" at once, written right behind (0.1.80, B2).</summary>
    [RelayCommand]
    public Task ApproveRowAsync(ConceptCardViewModel? card) => RowAsync(card, ConceptStatus.Approved,
        (c, show) => _actions.ApproveAsync(c.Concept, this, show, (back, error) => Restore(c, back, error)));

    /// <summary>Takes an approved concept back to the new ones (row button, key A in the approved list).</summary>
    [RelayCommand]
    public Task UnapproveRowAsync(ConceptCardViewModel? card) => RowAsync(card, ConceptStatus.New, async (c, show) =>
    {
        await _actions.UnapproveAsync(c.Concept, this).ConfigureAwait(true);
        await show().ConfigureAwait(true);
    });

    /// <summary>Deletes at once, without a reason (row button, key D or Delete); the detail panel's Delete asks why.</summary>
    [RelayCommand]
    public Task TrashRowAsync(ConceptCardViewModel? card) => RowAsync(card, ConceptStatus.Trashed, async (c, show) =>
    {
        await _actions.TrashAsync([c.Concept], TrashReason.None, this).ConfigureAwait(true);
        await show().ConfigureAwait(true);
    });

    /// <summary>Opens <paramref name="card"/> in the detail panel, after asking when unsaved edits would be lost; false when the user stays.</summary>
    public async Task<bool> ChooseAsync(ConceptCardViewModel? card)
    {
        if (ReferenceEquals(card, Detail.Card))
        {
            return true;
        }

        if (!await Detail.LeaveAsync().ConfigureAwait(true))
        {
            // The user stays: the list shows the open concept again.
            Mark(Detail.Card);
            return false;
        }

        await Detail.LoadAsync(card).ConfigureAwait(true);
        Mark(card);
        return true;
    }

    /// <inheritdoc />
    public override Task<bool> CanLeaveAsync() => Detail.LeaveAsync();

    /// <summary>
    /// Shows the page. 0.1.40 (the developer: "program hantal"): what the page read is kept. The model bar is read once per profile and
    /// again only after the profile changed or the user left a page that changes settings (<see cref="ConceptEvents.SettingsChanged"/>);
    /// the lists are read once per profile and kept current by <see cref="ConceptEvents.Changed"/>. A change made elsewhere while the page
    /// was not shown is read in the background after the page is back: the last known list is on screen at once and changes in place (the
    /// rows keep their objects, so the scroll position stays). Coming back without any change reads nothing.
    /// </summary>
    public override async Task ActivateAsync()
    {
        if (!_attached)
        {
            _attached = true;
            _events.Changed += async (sender, change) =>
            {
                // Its own change is on screen already; only its two lists count (0.1.82, B3b); hidden it is only marked (read when shown).
                if (!ReferenceEquals(sender, this) && change.Concerns(ConceptStatus.New, ConceptStatus.Approved) && ReadNowOrMarkStale())
                {
                    await SafeAsync(ReloadAsync).ConfigureAwait(true);
                }
            };
            _events.SettingsChanged += (_, _) =>
            {
                // A store wrote settings (0.1.80, B6a). While the page is shown it is the page's own bar (it shows its choice already).
                if (!Shown)
                {
                    _settingsRead = false;
                }
            };
        }

        Shown = true;
        var profile = _session.Profile?.Id;

        // Each part's time goes to the log ("page.concepts.<part> <ms>") so a slow page change shows which part holds it.
        if (!_loadedOnce)
        {
            using (_timer.Step("page.concepts.library", countConnections: true))
            {
                await Documents.Library.ProfileChangedAsync().ConfigureAwait(true);
            }
        }

        if (!_settingsRead || _settingsProfile != profile)
        {
            using (_timer.Step("page.concepts.research_settings"))
            {
                Research.LoadSettings();
            }

            using (_timer.Step("page.concepts.settings", countConnections: true))
            {
                await LoadSettingsAsync(newProfile: !_loadedOnce).ConfigureAwait(true);
            }
        }

        _loadedOnce = true;
        if (!_listRead || _listProfile != profile)
        {
            // Another profile's list is never shown: read before the page counts as loaded.
            using (_timer.Step("page.concepts.reload", countConnections: true))
            {
                await ReloadAsync().ConfigureAwait(true);
            }
        }
        else if (Stale)
        {
            // The kept list is on screen; what changed meanwhile comes in the background.
            Stale = false;
            _ = SafeAsync(async () =>
            {
                using (_timer.Step("page.concepts.refresh", countConnections: true))
                {
                    await ReloadAsync().ConfigureAwait(true);
                }
            });
        }
    }

    /// <inheritdoc />
    public override async Task ProfileChangedAsync()
    {
        // Everything on the page belonged to the old profile: its lines, its topic list, the open concept (a running AI edit is canceled).
        Status = string.Empty;
        Topics.Clear();
        Ideas.Clear();
        Documents.Clear();
        Research.Clear();
        using (_timer.Step("page.concepts.profile_changed.library", countConnections: true))
        {
            await Documents.Library.ProfileChangedAsync().ConfigureAwait(true);
        }

        using (_timer.Step("page.concepts.profile_changed.detail", countConnections: true))
        {
            await Detail.LoadAsync(null).ConfigureAwait(true);
        }

        using (_timer.Step("page.concepts.profile_changed.settings", countConnections: true))
        {
            await LoadSettingsAsync(newProfile: true).ConfigureAwait(true);
        }

        _loadedOnce = true;
        using (_timer.Step("page.concepts.profile_changed.reload", countConnections: true))
        {
            await ReloadAsync().ConfigureAwait(true);
        }
    }

    /// <inheritdoc />
    public override void CancelWork()
    {
        Topics.CancelAll();
        Ideas.Cancel();
        Documents.CancelAll();
        Research.CancelAll();
        Detail.CancelWork();
    }

    partial void OnSelectedNewChanged(ConceptCardViewModel? value)
    {
        // A row leaving the list sets the selection to nothing: the panel keeps its concept.
        if (value is not null && !_choosing)
        {
            _ = SafeAsync(() => ChooseAsync(value));
        }
    }

    partial void OnSelectedApprovedChanged(ConceptCardViewModel? value)
    {
        if (value is not null && !_choosing)
        {
            _ = SafeAsync(() => ChooseAsync(value));
        }
    }

    partial void OnSearchChanged(string value)
    {
        Filter();
        OnPropertyChanged(nameof(EmptyText));
    }

    private void SetList(bool approved)
    {
        ShowApproved = approved;

        // A click on the segment that is already on unchecks its toggle: telling both again puts it right.
        OnPropertyChanged(nameof(ShowApproved));
        OnPropertyChanged(nameof(ShowNew));
    }

    private async Task RowAsync(ConceptCardViewModel? card, ConceptStatus status, Func<ConceptCardViewModel, Func<Task>, Task> change)
    {
        card ??= ShowApproved ? SelectedApproved : SelectedNew;
        if (card is null)
        {
            return;
        }

        // The open concept's unsaved edits are not thrown away without asking; "stay" leaves everything as it is.
        var open = ReferenceEquals(card, Detail.Card);
        if (open && !await Detail.LeaveAsync().ConfigureAwait(true))
        {
            return;
        }

        try
        {
            // The change says when the page shows it: an approval before its write (0.1.80, B2), the others after theirs.
            await change(card, () => ShowAsync(card, status, open)).ConfigureAwait(true);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "The concept's status could not be changed to {Status}", status);
            Status = _text.Format("error.generic", ex.Message);
        }
    }

    private async Task ShowAsync(ConceptCardViewModel card, ConceptStatus status, bool open)
    {
        Detail.Follow(card, status);

        // The developer (19 Nov 2026): after an approval the page goes to "Approved" at once, with the approved concept chosen.
        Move(card, status, selectNext: open && status != ConceptStatus.Approved);
        if (status == ConceptStatus.Approved)
        {
            await ShowApprovedAsync(card).ConfigureAwait(true);
        }
    }

    /// <summary>The approval of <paramref name="card"/> was not saved: back, the page says why, the panel keeps what was typed.</summary>
    private void Restore(ConceptCardViewModel card, ConceptStatus status, string error)
    {
        Detail.Follow(card, status, keepWork: true);
        Move(card, status, selectNext: false);
        SetList(approved: status == ConceptStatus.Approved);
        Mark(Detail.Card);
        Status = error;
    }

    /// <summary>
    /// Shows the approved list with <paramref name="card"/> chosen and open in the panel (the search is emptied when it hides the
    /// card). Another concept with unsaved edits in the panel stays open: nothing is lost and nothing is asked.
    /// </summary>
    private async Task ShowApprovedAsync(ConceptCardViewModel card)
    {
        if (Search.Length > 0 && !Approved.Contains(card))
        {
            Search = string.Empty;
        }

        SetList(approved: true);
        if (ReferenceEquals(Detail.Card, card) || Detail.Unsaved)
        {
            Mark(Detail.Card);
            return;
        }

        await ChooseAsync(card).ConfigureAwait(true);
    }

    /// <summary>
    /// Moves <paramref name="card"/> to the list of <paramref name="status"/> (or out of both) at its place by number. With
    /// <paramref name="selectNext"/> (a row's action on the open concept) the list it left selects its next concept and the panel shows it,
    /// so A / D can go through the list one by one.
    /// </summary>
    private void Move(ConceptCardViewModel card, ConceptStatus status, bool selectNext)
    {
        var from = NewConcepts.Contains(card) ? NewConcepts : Approved.Contains(card) ? Approved : null;
        var index = from?.IndexOf(card) ?? -1;
        NewConcepts.Remove(card);
        _approved.Remove(card);
        switch (status)
        {
            case ConceptStatus.New:
                NewConcepts.Insert(Place(NewConcepts, card), card);
                break;
            case ConceptStatus.Approved:
                _approved.Insert(Place(_approved, card), card);
                break;
        }

        Filter();
        Headers();
        if (!selectNext || from is null)
        {
            return;
        }

        var next = from.Count == 0 ? null : from[Math.Clamp(index, 0, from.Count - 1)];
        _ = SafeAsync(() => ChooseAsync(next));
    }

    private void AddNew(IReadOnlyList<Concept> accepted)
    {
        foreach (var concept in accepted.Where(c => NewConcepts.All(n => n.Id != c.Id)))
        {
            var card = new ConceptCardViewModel(concept, _text, _format);
            NewConcepts.Insert(Place(NewConcepts, card), card);
        }

        Headers();
    }

    /// <summary>Where <paramref name="card"/> goes in <paramref name="list"/> so that it stays in the store's order (the highest number first).</summary>
    private static int Place(IList<ConceptCardViewModel> list, ConceptCardViewModel card)
    {
        var index = 0;
        while (index < list.Count && list[index].Concept.Number > card.Concept.Number)
        {
            index++;
        }

        return index;
    }

    /// <summary>The list rows match the panel's concept (or nothing), without opening anything again.</summary>
    private void Mark(ConceptCardViewModel? card)
    {
        _choosing = true;
        try
        {
            SelectedNew = card is not null && NewConcepts.Contains(card) ? card : null;
            SelectedApproved = card is not null && Approved.Contains(card) ? card : null;
        }
        finally
        {
            _choosing = false;
        }
    }

    /// <summary>
    /// Reads both lists and rebuilds them without an await in between (a reload and a batch arriving at the same time cannot add a card
    /// twice). Cards still listed keep their object, so the open concept stays open (a video finishing in the background reloads this page).
    /// </summary>
    private async Task ReloadAsync()
    {
        Stale = false;
        IReadOnlyList<Concept> fresh = [];
        IReadOnlyList<Concept> approved = [];
        var profile = _session.Profile;
        if (profile is not null)
        {
            // As the screen shows them: an approval still being written stays approved (0.1.80, B2).
            (fresh, approved) = await _actions.ListAsync(profile.Id).ConfigureAwait(true);
            if (_session.Profile?.Id != profile.Id)
            {
                return;
            }
        }

        var cards = NewConcepts.Concat(_approved).GroupBy(c => c.Id).ToDictionary(g => g.Key, g => g.First());
        if (Detail.Card is { } open)
        {
            cards.TryAdd(open.Id, open);
        }

        ConceptCardViewModel Card(Concept concept)
        {
            if (!cards.TryGetValue(concept.Id, out var card))
            {
                return new ConceptCardViewModel(concept, _text, _format);
            }

            card.Concept.Status = concept.Status;
            return card;
        }

        Collections.CollectionSync.Apply(NewConcepts, fresh.DistinctBy(c => c.Id).Select(Card).ToList());
        _listProfile = profile?.Id;
        _listRead = true;
        _approved.Clear();
        _approved.AddRange(approved.DistinctBy(c => c.Id).Select(Card));
        Filter();
        Headers();
        Mark(Detail.Card);
        if (Detail.Card is { } shown && !NewConcepts.Contains(shown) && !_approved.Contains(shown) && !Detail.Unsaved)
        {
            // Queued, produced or deleted on another page: the panel shows its status (read-only) and the list does not hold it any more.
            await Detail.LoadAsync(shown).ConfigureAwait(true);
        }

        Topics.Refresh();
        Ideas.Refresh();
        Documents.Refresh();
        Research.Refresh();
    }

    /// <summary>Reads the model bar for the selected profile and remembers for which one.</summary>
    private async Task LoadSettingsAsync(bool newProfile)
    {
        var profile = _session.Profile;

        // Marked before reading: a change heard while it reads marks it again, so it is read once more at the next visit.
        _settingsProfile = profile?.Id;
        _settingsRead = true;
        try
        {
            await Settings.LoadAsync(profile, newProfile).ConfigureAwait(true);
        }
        catch
        {
            _settingsRead = false;
            throw;
        }
    }

    private void Filter()
    {
        var search = TurkishFold.Fold(Search);
        Collections.CollectionSync.Apply(Approved, _approved.Where(c => search.Length == 0 || TurkishFold.Fold(c.Title).Contains(search, StringComparison.Ordinal)).ToList());
    }

    private void Headers()
    {
        NewHeader = _text.Format("concepts.list.new", NewConcepts.Count);
        ApprovedHeader = _text.Format("concepts.list.approved", _approved.Count);
        OnPropertyChanged(nameof(EmptyText));
    }

    private void UpdateWorking() => Working = Runner.Busy || Topics.Suggesting || Documents.Finding || Research.Searching || Documents.Library.Busy || Detail.AiRunning;

    private async Task SafeAsync(Func<Task> work)
    {
        try
        {
            await work().ConfigureAwait(true);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Concept page update failed");
            Status = _text.Format("error.generic", ex.Message);
        }
    }
}
