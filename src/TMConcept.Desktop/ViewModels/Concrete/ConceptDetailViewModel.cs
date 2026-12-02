using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Activity;
using TMConcept.Core.Concepts;
using TMConcept.Core.Models;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Profiles;
using TMConcept.Core.Scenes;
using TMConcept.Core.Text;
using TMConcept.Desktop.Concepts;
using TMConcept.Desktop.Dialogs;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Startup;
using TMConcept.Desktop.Work;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// The detail panel of a concept (0.1.13, the developer: "a click must not open it under its row; a special area elsewhere on the
/// screen, with the editing there"), one per page that lists concepts. Viewing: title, number, status, words and length, the full text,
/// and the actions for its status: a new one can be approved, an approved one taken back; both can be edited by hand or with AI and
/// deleted (with a reason: the topic, the telling, or just delete). A queued or produced concept is read-only, with the note where to
/// change it. Editing: title, summary and text, placeholders at the cursor, Save / Cancel. AI edit: "What should change?", the estimate,
/// Send; ONE call with the concept step's model and effort of the host page's picker (<see cref="Attach"/>); the result opens in the
/// editor and changes nothing before Save; a failed, cut or canceled call says why and what it cost. Unsaved changes are never thrown
/// away without asking (<see cref="LeaveAsync"/>); approving or deleting the concept being edited closes the editor and cancels a running
/// AI edit. Saving a new title or summary drops its meaning-check vectors and runs the word check against the profile's other concepts:
/// a look-alike is a yellow note, not a block.
/// </summary>
public sealed partial class ConceptDetailViewModel(ICurrentProfile session, IConceptStore concepts, IConceptActions actions, IActivityLog activity,
    IConfirmDialog confirm, IWorkStatus work, ISpendingMeter spending, IAppText text, ISceneWarnings warnings, IConceptDetailText lines, IConceptEditChecks checks, IConceptTextSave save, IConceptAiEditCall aiEdit, IConceptEditorFields editor, ILogger<ConceptDetailViewModel> logger)
    : ViewModelBase
{
    private StepPickerViewModel? _picker;
    private object _owner = new();
    private Concept? _aiBase;
    private bool _aiFromEditor;
    private bool _aiEditorWasAi;
    private CancellationTokenSource? _aiCancel;
    private int _load;

    /// <summary>
    /// The instructions of the AI edits whose results the editor holds (edits can follow each other before one Save): kept as the
    /// profile's wishes only when the editor is saved, forgotten when it is canceled.
    /// </summary>
    private readonly List<string> _aiWishes = [];

    /// <summary>The panel approved, took back or trashed its concept: the host moves the card.</summary>
    public event EventHandler<ConceptStatusChange>? Changed;

    /// <summary>The concept shown (null = none).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Title), nameof(Lines), nameof(Summary), nameof(SourcesLine))]
    public partial ConceptCardViewModel? Card { get; private set; }

    /// <summary>What the panel shows.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty), nameof(IsViewing), nameof(IsEditing), nameof(IsAiEditing))]
    public partial DetailMode Mode { get; private set; }

    /// <summary>No concept is chosen.</summary>
    public bool IsEmpty => Mode == DetailMode.Empty;

    /// <summary>The text is shown with its actions.</summary>
    public bool IsViewing => Mode == DetailMode.Viewing;

    /// <summary>The editors are shown.</summary>
    public bool IsEditing => Mode == DetailMode.Editing;

    /// <summary>The AI edit box is shown.</summary>
    public bool IsAiEditing => Mode == DetailMode.AiEditing;

    /// <summary>"#12 Greek fire".</summary>
    public string Title => Card?.Title ?? string.Empty;

    /// <summary>The summary.</summary>
    public string Summary => Card?.Summary ?? string.Empty;

    /// <summary>"Sources: Byzantine trade; The Nika riots" for a concept made from documents (empty otherwise).</summary>
    public string SourcesLine => Card?.Concept.Sources is { Length: > 0 } sources ? text.Format("detail.sources", sources) : string.Empty;

    /// <summary>The full text, line by line (scene lines set apart).</summary>
    public IReadOnlyList<ContentLine> Lines => Card?.Lines ?? (IReadOnlyList<ContentLine>)[];

    /// <summary>"210 words · ~1:24 · 11 Nov".</summary>
    [ObservableProperty]
    public partial string MetaLine { get; private set; } = string.Empty;

    /// <summary>"New", "Approved", "Queued" or "Produced".</summary>
    public string StatusText => lines.Status(Card?.Concept.Status);

    /// <summary>The text can be changed (new or approved concepts only).</summary>
    public bool CanEdit => Card?.Concept.Status is ConceptStatus.New or ConceptStatus.Approved;

    /// <summary>A new concept: Approve is offered.</summary>
    public bool CanApprove => Card?.Concept.Status == ConceptStatus.New;

    /// <summary>An approved concept: Unapprove is offered.</summary>
    public bool CanUnapprove => Card?.Concept.Status == ConceptStatus.Approved;

    /// <summary>Where a read-only concept is changed (empty for an editable one).</summary>
    public string ReadOnlyNote => lines.ReadOnlyNote(Card?.Concept.Status);

    /// <summary>The yellow line of a concept whose scenes fail the scene check (empty when they pass).</summary>
    [ObservableProperty]
    public partial string SceneWarning { get; private set; } = string.Empty;

    /// <summary>A yellow note (the saved title looks like another concept) or why an action did not run.</summary>
    [ObservableProperty]
    public partial string Notice { get; set; } = string.Empty;

    /// <summary>The editor: the title, summary and text being edited and the lines under them.</summary>
    public IConceptEditorFields Editor { get; } = editor;

    /// <summary>What should change (the user's wish).</summary>
    [ObservableProperty]
    public partial string AiInstruction { get; set; } = string.Empty;

    /// <summary>Longest wish.</summary>
    public int AiInstructionMax => ConceptLimits.ExtraPromptMax;

    /// <summary>The estimate of one AI edit ("≈ 0.01 $–0.02 $").</summary>
    [ObservableProperty]
    public partial string AiPrice { get; set; } = string.Empty;

    /// <summary>What the last AI edit did when it brought nothing (why, and what it cost).</summary>
    [ObservableProperty]
    public partial string AiStatus { get; set; } = string.Empty;

    /// <summary>The last AI edit failed (its line is red; a cancel is not a failure).</summary>
    [ObservableProperty]
    public partial bool AiFailed { get; set; }

    /// <summary>The AI edit call runs.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AiIdle))]
    public partial bool AiRunning { get; set; }

    /// <summary>The AI edit call does not run (Send can be pressed).</summary>
    public bool AiIdle => !AiRunning;

    /// <summary>The steps of the running AI edit call.</summary>
    public CallStatusViewModel AiCall { get; } = new(text);

    /// <summary>Whether something typed would be lost: the editor's changes (an AI result always counts), a typed wish, a running AI edit.</summary>
    public bool Unsaved => AiRunning
        || (Mode == DetailMode.AiEditing && (AiInstruction.Trim().Length > 0 || _aiFromEditor))
        || (Mode == DetailMode.Editing && Editor.Changed);

    /// <summary>
    /// Uses the host page's picker (its concept step's model and effort; its key dialog) and names the host as the sender of the changes
    /// it tells the other pages.
    /// </summary>
    public void Attach(StepPickerViewModel picker, object owner)
    {
        _picker = picker;
        _owner = owner;
    }

    /// <summary>Shows <paramref name="card"/> (null = none); whatever was open is closed (ask <see cref="LeaveAsync"/> first).</summary>
    public async Task LoadAsync(ConceptCardViewModel? card)
    {
        var mine = ++_load;
        DropWork();
        Notice = string.Empty;
        SceneWarning = string.Empty;
        Card = card;
        Mode = card is null ? DetailMode.Empty : DetailMode.Viewing;
        MetaLine = string.Empty;
        Notify();
        if (card is null)
        {
            return;
        }

        // An approval read the whole concept moments ago (0.1.80, B2): its text is shown, not read twice.
        var full = card.Concept.Content.Length > 0 ? card.Concept : await concepts.GetAsync(card.Id, CancellationToken.None).ConfigureAwait(true);
        if (mine != _load || full is null)
        {
            return;
        }

        card.Concept.Status = full.Status;
        card.ShowContent(full.Content);
        SceneWarning = warnings.Line(full.Content, full.Language, session.Profile);
        MetaLine = lines.Meta(full);
        Notify();
    }

    /// <summary>
    /// The card's status was changed outside the panel (a row button): the panel follows it, closing the editor and canceling a running AI
    /// edit; a trashed concept leaves the panel. <paramref name="keepWork"/>: a failed approval going back keeps unsaved work (0.1.80 review).
    /// </summary>
    public void Follow(ConceptCardViewModel card, ConceptStatus status, bool keepWork = false)
    {
        ArgumentNullException.ThrowIfNull(card);
        if (!ReferenceEquals(card, Card))
        {
            return;
        }

        card.Concept.Status = status;
        if (!keepWork || !Unsaved)
        {
            DropWork();
            Card = status == ConceptStatus.Trashed ? null : Card;
            Mode = Card is null ? DetailMode.Empty : DetailMode.Viewing;
        }

        Notify();
    }

    /// <summary>
    /// Asks before unsaved changes would be lost (another concept chosen, another tab or profile): true when nothing is lost or the user
    /// lets it go (the editor closes, a running AI edit is canceled); false when the user stays.
    /// </summary>
    public async Task<bool> LeaveAsync()
    {
        if (!Unsaved)
        {
            return true;
        }

        var answer = await confirm.AskAsync(text["detail.unsaved.title"], text["detail.unsaved"], text["detail.unsaved.discard"], danger: false,
            cancelText: text["detail.unsaved.stay"]).ConfigureAwait(true);
        if (!answer.Confirmed)
        {
            return false;
        }

        DropWork();
        Mode = Card is null ? Mode : DetailMode.Viewing;
        return true;
    }

    /// <summary>Stops a running AI edit (the profile changes or the window closes).</summary>
    public void CancelWork() => _aiCancel?.Cancel();

    /// <summary>Opens the text in the editor (from the AI box opened in the editor: back to the editor with its unsaved text).</summary>
    [RelayCommand]
    public async Task EditAsync()
    {
        if (Card is not { } card || !CanEdit || AiRunning || Mode == DetailMode.Editing)
        {
            return;
        }

        if (Mode == DetailMode.AiEditing && _aiFromEditor)
        {
            CancelAiEdit();
            return;
        }

        if (await concepts.GetAsync(card.Id, CancellationToken.None).ConfigureAwait(true) is not { } full)
        {
            return;
        }

        _aiBase = null;
        _aiFromEditor = false;
        _aiWishes.Clear();
        OpenEditor(full.Title, full.Summary, full.Content, string.Empty, string.Empty, fromAi: false);
    }

    /// <summary>Saves the edited text (it must still have something to narrate); the card and the panel show it at once.</summary>
    [RelayCommand]
    public async Task SaveEditAsync()
    {
        if (Card is not { } card || Mode != DetailMode.Editing)
        {
            return;
        }

        var (title, summary, content) = checks.Clean(Editor.EditHeadline, Editor.EditSummary, Editor.EditText);
        if (checks.Problem(title, content) is { } problem)
        {
            Editor.EditStatus = problem;
            return;
        }

        // A new title or summary: the meaning check's vectors (made from them) are dropped with the save, and the word check looks for a
        // look-alike among the profile's other concepts (only a note).
        var (error, notice) = await save.SaveAsync(card, title, summary, content, session.Profile, _aiWishes).ConfigureAwait(true);
        if (error is not null)
        {
            Editor.EditStatus = error;
            return;
        }

        SceneWarning = warnings.Line(content, card.Concept.Language, session.Profile);
        _aiWishes.Clear();
        CloseEditor();
        Mode = DetailMode.Viewing;
        Notice = notice;
        MetaLine = lines.Meta(card.Concept);
        Notify();

        // Other pages (trash, video) list titles too: the board heard of the new title from the store and told them (0.1.82).
    }

    /// <summary>Closes the editor without saving.</summary>
    [RelayCommand]
    public void CancelEdit()
    {
        _aiWishes.Clear();
        CloseEditor();
        if (Card is not null)
        {
            Mode = DetailMode.Viewing;
        }
    }

    /// <summary>
    /// Opens the AI edit box (from the editor: the editor's unsaved title, summary and text are what the model edits, so edits can follow
    /// each other before one Save).
    /// </summary>
    [RelayCommand]
    public async Task AiEditAsync()
    {
        if (Card is not { } card || AiRunning || Mode == DetailMode.AiEditing)
        {
            return;
        }

        if (session.Profile is null)
        {
            // Said, not ignored (0.1.15 returned without a word); the profile page opens with a new profile.
            Notice = text["profile.needed"];
            activity.Add(ActivityLevel.Warning, Notice);
            session.AskForProfile();
            return;
        }

        if (await concepts.GetAsync(card.Id, CancellationToken.None).ConfigureAwait(true) is not { } full
            || full.Status is not (ConceptStatus.New or ConceptStatus.Approved))
        {
            // Only new and approved concepts are edited (a queued or made one already went on to its video).
            Notice = text["concepts.ai.not_editable"];
            return;
        }

        _aiFromEditor = Mode == DetailMode.Editing;
        _aiEditorWasAi = _aiFromEditor && Editor.FromAi;
        if (_aiFromEditor)
        {
            (full.Title, full.Summary, full.Content) = checks.Clean(Editor.EditHeadline, Editor.EditSummary, Editor.EditText);
        }
        else
        {
            _aiWishes.Clear();
        }

        _aiBase = full;
        CloseEditor();
        AiInstruction = string.Empty;
        AiStatus = string.Empty;
        AiFailed = false;
        Mode = DetailMode.AiEditing;
        await AiEstimateAsync().ConfigureAwait(true);
    }

    /// <summary>
    /// Sends the AI edit: the concept model is made ready like for a run (key, saved for the profile), then ONE call. Its result opens in
    /// the editor (nothing is saved yet); a failure, a cut-off answer or a cancel keep the box open with the reason and the cost.
    /// </summary>
    [RelayCommand]
    public async Task SendAiEditAsync()
    {
        if (AiRunning || Card is not { } card || _aiBase is not { } concept || _picker is not { } picker)
        {
            return;
        }

        var instruction = TextClean.Clean(AiInstruction, ConceptLimits.ExtraPromptMax).Trim();
        var refusal = aiEdit.Refusal(session.Profile, instruction, picker);
        if (refusal is not null || session.Profile is not { } profile)
        {
            // Said, not ignored: red under the box; without a profile the profile page opens with a new one.
            AiFailed = true;
            AiStatus = refusal ?? string.Empty;
            if (session.Profile is null)
            {
                session.AskForProfile();
            }

            return;
        }

        AiFailed = false;
        AiStatus = string.Empty;
        AiRunning = true;
        AiCall.PropertyChanged += OnAiCall;
        AiCall.Preparing();
        using var cancel = new CancellationTokenSource();
        _aiCancel = cancel;
        try
        {
            // The box that asked still waits for the answer: the same profile, the same concept, the box still open.
            bool Open() => session.Profile?.Id == profile.Id && ReferenceEquals(Card, card) && Mode == DetailMode.AiEditing;
            var (edited, line, failed) = await aiEdit.RunAsync(profile, concept, card.Title, instruction, picker, AiCall, Open, cancel.Token).ConfigureAwait(true);
            if (edited is null)
            {
                AiFailed = failed;
                AiStatus = line;
                return;
            }

            string lookAlike;
            try
            {
                lookAlike = await checks.LookAlikeAsync(profile, card, edited.Title, edited.Summary).ConfigureAwait(true);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // The look-alike read failed after a paid edit (a locked database, a full disk): said like a failed edit, the box stays open.
                logger.LogError(ex, "AI edit failed");
                var failure = text.Format("error.generic", ex.Message);
                activity.Add(ActivityLevel.Error, failure);
                AiFailed = true;
                AiStatus = failure;
                return;
            }

            if (!Open())
            {
                return;
            }

            _aiBase = null;
            _aiFromEditor = false;
            _aiWishes.Add(instruction);
            OpenEditor(edited.Title, edited.Summary, edited.Content, line, lookAlike, fromAi: true);
        }
        finally
        {
            _aiCancel = null;
            AiCall.PropertyChanged -= OnAiCall;
            AiCall.Stop();
            work.Clear(AiCall);
            AiRunning = false;

            // The edit call's run is saved: the spending pill reads the month again.
            await spending.EndAsync(AiCall).ConfigureAwait(true);
        }
    }

    /// <summary>Cancel in the AI box: stops a running call (the box stays with what it cost), otherwise closes the box.</summary>
    [RelayCommand]
    public void CancelAiEdit()
    {
        if (_aiCancel is { } running)
        {
            running.Cancel();
            return;
        }

        var unsaved = _aiBase;
        var fromEditor = _aiFromEditor;
        _aiBase = null;
        _aiFromEditor = false;
        if (fromEditor && unsaved is not null && Card is not null)
        {
            // Opened from the editor: back to it with its unsaved title, summary and text (nothing typed there is lost).
            OpenEditor(unsaved.Title, unsaved.Summary, unsaved.Content, string.Empty, string.Empty, _aiEditorWasAi);
            return;
        }

        Mode = Card is null ? DetailMode.Empty : DetailMode.Viewing;
    }

    /// <summary>Approves the concept: shown approved at once, written right behind; a failed write puts it back with the reason (0.1.80).</summary>
    [RelayCommand]
    public Task ApproveAsync() =>
        ChangeAsync(ConceptStatus.Approved, (card, show) => actions.ApproveAsync(card.Concept, _owner, show, (back, error) => Show(card, back, error)));

    /// <summary>A change that is shown after its write (it asks nothing).</summary>
    private static Func<ConceptCardViewModel, Func<Task>, Task> Always(Func<ConceptCardViewModel, Task> change) => async (card, show) =>
    {
        await change(card).ConfigureAwait(true);
        await show().ConfigureAwait(true);
    };

    /// <summary>Takes the approved concept back to the new ones.</summary>
    [RelayCommand]
    public Task UnapproveAsync() => ChangeAsync(ConceptStatus.New, Always(card => actions.UnapproveAsync(card.Concept, _owner)));

    /// <summary>Deletes because the topic was not liked: new concepts and topics stay away from it.</summary>
    [RelayCommand]
    public Task TrashTopicAsync() => TrashAsync(TrashReason.Topic);

    /// <summary>Deletes because the telling was not liked: new concepts avoid that kind of telling.</summary>
    [RelayCommand]
    public Task TrashTellingAsync() => TrashAsync(TrashReason.Telling);

    /// <summary>Deletes without a reason (it still counts for the duplicate check).</summary>
    [RelayCommand]
    public Task TrashJustAsync() => TrashAsync(TrashReason.None);

    partial void OnAiInstructionChanged(string value) => _ = SafeAsync(AiEstimateAsync);

    private Task TrashAsync(TrashReason reason) => ChangeAsync(ConceptStatus.Trashed, Always(card => actions.TrashAsync([card.Concept], reason, _owner)));

    private async Task ChangeAsync(ConceptStatus status, Func<ConceptCardViewModel, Func<Task>, Task> change)
    {
        if (Card is not { } card)
        {
            return;
        }

        try
        {
            await change(card, () => Show(card, status)).ConfigureAwait(true);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "The concept's status could not be changed to {Status}", status);
            Notice = text.Format("error.generic", ex.Message);
        }
    }

    // The panel follows the status and tells its page, which moves the card (a failed approval: back, the reason under it, typed work kept).
    private Task Show(ConceptCardViewModel card, ConceptStatus status, string? notice = null)
    {
        Follow(card, status, keepWork: notice is not null);
        Notice = notice ?? Notice;
        Changed?.Invoke(this, new ConceptStatusChange(card, status));
        return Task.CompletedTask;
    }

    /// <summary>Closes the editor and the AI box and cancels a running AI edit (nothing is saved).</summary>
    private void DropWork()
    {
        _aiCancel?.Cancel();
        _aiBase = null;
        _aiFromEditor = false;
        _aiWishes.Clear();
        AiStatus = string.Empty;
        AiFailed = false;
        CloseEditor();
    }

    private void CloseEditor() => Editor.Close();

    private void OpenEditor(string title, string summary, string content, string info, string notice, bool fromAi)
    {
        Editor.Open(title, summary, content, info, notice, fromAi);
        Mode = DetailMode.Editing;
    }

    private void Notify()
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Summary));
        OnPropertyChanged(nameof(SourcesLine));
        OnPropertyChanged(nameof(Lines));
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(CanEdit));
        OnPropertyChanged(nameof(CanApprove));
        OnPropertyChanged(nameof(CanUnapprove));
        OnPropertyChanged(nameof(ReadOnlyNote));
    }

    /// <summary>The estimate of one AI edit with the concept model now chosen.</summary>
    private async Task AiEstimateAsync()
    {
        if (_aiBase is not { } concept || session.Profile is not { } profile || _picker is not { } picker)
        {
            return;
        }

        AiPrice = await aiEdit.EstimateAsync(profile, concept, AiInstruction, picker).ConfigureAwait(true);
    }

    private void OnAiCall(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(CallStatusViewModel.Text) && AiCall.Active)
        {
            work.Show(AiCall, text.Format("work.ai_edit", AiCall.Text));
        }
    }

    private async Task SafeAsync(Func<Task> work)
    {
        try
        {
            await work().ConfigureAwait(true);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Concept detail update failed");
            Notice = text.Format("error.generic", ex.Message);
        }
    }
}
