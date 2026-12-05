using Avalonia.Headless.XUnit;
using Shouldly;
using TMConcept.Core.Activity;
using TMConcept.Core.Concepts;
using TMConcept.Core.Models;
using TMConcept.Core.Notifications;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Profiles;
using TMConcept.Core.Scenes;
using TMConcept.Core.Styles;
using TMConcept.Core.Videos;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Startup;
using TMConcept.Desktop.Videos;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// The video page's parts (0.1.88, big classes 1), each with fakes for what it stores or tells: the approved list, the queue, the made
/// videos, the estimate, the last video's line, the failure words, the outcome lines, the queue's run and the models bar.
/// </summary>
public sealed class VideoPagePartsTests
{
    private static Concept Concept(string title, int number = 1, ConceptStatus status = ConceptStatus.Approved) =>
        new() { Title = title, Number = number, Status = status, Summary = "s", Content = "c", Language = "en" };

    [AvaloniaFact]
    public void TheApprovedListKeepsItsCardsAndOnlyTheUsersChoicePicksOne()
    {
        using var h = new DesktopHarness();
        var text = h.Get<IAppText>();
        var list = new VideoApprovedListViewModel(text, h.Get<ISceneFormat>(), new TMConcept.Tests.Fakes.FakeShapeFilter());
        var first = Concept("Walls");
        var second = Concept("Fire", 2);
        list.Apply([first, second], null);
        var card = list.Items[0];
        var picked = new List<ConceptCardViewModel>();
        list.Picked += (_, c) => picked.Add(c);

        // The detail panel's card is reused when its concept comes back to the list.
        var open = new ConceptCardViewModel(Concept("Siege", 3), text, h.Get<ISceneFormat>());
        list.Apply([second, first, open.Concept], open);

        list.Items.ShouldContain(card);
        list.Items.ShouldContain(open);
        list.Header.ShouldBe(text.Format("video.approved", 3));
        list.Empty.ShouldBeEmpty();

        list.Mark(card);
        list.Selected.ShouldBeSameAs(card);
        picked.ShouldBeEmpty("a mark of the page opens nothing");
        list.Selected = open;
        picked.ShouldBe([open]);

        list.Apply([], null);
        list.Empty.ShouldBe(text["video.approved.empty"]);
    }

    [AvaloniaFact]
    public async Task TheQueueKeepsItsRowsSaysTheLastFailureAndStoresItsOrder()
    {
        using var h = new DesktopHarness();
        var text = h.Get<IAppText>();
        var store = new FakeQueueStore();
        var list = new VideoQueueListViewModel(store, h.Get<IVideoFailureText>(), text, h.Get<ISceneFormat>());
        var walls = Concept("Walls", 1, ConceptStatus.Queued);
        var fire = Concept("Fire", 2, ConceptStatus.Queued);
        var first = new QueueItem { ConceptId = walls.Id };
        var failed = new QueueItem { ConceptId = fire.Id, LastErrorCode = "render", LastErrorDetail = "boom", FailedUsd = 0.25m };
        list.Apply([first, failed], [walls, fire]);
        var row = list.Rows[0];

        row.Title.ShouldBe("#1 Walls");
        list.Rows[1].Error.ShouldBe(h.Get<IVideoFailureText>().Of(failed));
        list.Holds(fire.Id).ShouldBeTrue();
        list.Header.ShouldBe(text.Format("video.queue", 2));

        list.Apply([first], [walls]);
        list.Rows.ShouldBe([row]);
        list.Holds(fire.Id).ShouldBeFalse();

        list.Apply([first, failed], [walls, fire]);
        var profile = Guid.NewGuid();
        await list.MoveAsync(profile, list.Rows[0], 1);
        store.Orders.Single().ShouldBe([failed.Id, first.Id]);
        await list.MoveAsync(profile, list.Rows[1], 1);
        store.Orders.Count.ShouldBe(1, "nothing moves past the end");

        var picked = new List<ConceptCardViewModel>();
        list.Picked += (_, c) => picked.Add(c);
        list.Selected = list.Rows[0];
        picked.Single().Id.ShouldBe(fire.Id);
    }

    [AvaloniaFact]
    public void AFailureSaysWhatItsTriesPaidUnlessTheReasonAlreadyDoes()
    {
        using var h = new DesktopHarness();
        var text = h.Get<IAppText>();
        var failures = h.Get<IVideoFailureText>();
        var paid = new QueueItem { LastErrorCode = "render", LastErrorDetail = "boom", FailedUsd = 0.5m };
        failures.Of(paid).ShouldBe(failures.Reason("render", "boom", 0.5m) + " " + text.Format("video.failed.spent", text.Usd(0.5m)));

        var free = new QueueItem { LastErrorCode = "render", LastErrorDetail = "boom" };
        failures.Of(free).ShouldBe(failures.Reason("render", "boom", 0));

        var cut = new QueueItem { LastErrorCode = VideoException.ProviderPrefix + "truncated", FailedUsd = 0.5m };
        failures.Of(cut).ShouldBe(failures.Reason(cut.LastErrorCode, string.Empty, 0.5m));
    }

    [AvaloniaFact]
    public void TheOutcomeLinesSayAFailureFirstThenItsWarningsAndEndARun()
    {
        using var h = new DesktopHarness();
        var text = h.Get<IAppText>();
        var activity = new FakeActivity();
        var notifier = new FakeNotifier();
        var report = new VideoOutcomeReport(activity, notifier, text, h.Get<IVideoFailureText>());
        var failure = new VideoException("boom") { Code = "render", SpentUsd = 0.1m, Warnings = [VideoWarnings.SpeechOff] };

        report.Failed("Walls", failure).ShouldBe(text.Format("video.last.failed", "Walls", text.Usd(0.1m)));

        activity.Lines.Select(l => l.Level).ShouldBe([ActivityLevel.Error, ActivityLevel.Warning]);
        activity.Lines[1].FileText.ShouldContain(ActivityPlaceholders.Title, Case.Sensitive, "a title never goes to the log file");
        notifier.Sent.Single().Message.Split('\n').Length.ShouldBe(2);

        report.Ended(new QueueRunResult(QueueRunEnd.Done, 1, 0)).ShouldBeNull();
        report.Ended(new QueueRunResult(QueueRunEnd.FailuresInRow, 0, 3)).ShouldBe(text.Format("video.queue.stopped.night", VideoQueueRunner.FailuresInRow));
        notifier.Sent.Count.ShouldBe(2);
        report.Ended(new QueueRunResult(QueueRunEnd.Stopped, 0, 0)).ShouldBe(text["video.queue.stopped.memory"]);
    }

    [AvaloniaFact]
    public async Task TheEstimateIsEmptyWithoutAQueueAndAsksForACodeModel()
    {
        using var h = new DesktopHarness();
        var text = h.Get<IAppText>();
        var estimate = h.Get<IVideoEstimate>();
        var models = new FakeModels();
        var profile = new Profile { Name = "P" };
        var row = new QueueRowViewModel(new QueueItem(), "#1 Walls");

        await estimate.UpdateAsync(profile, [], models);
        estimate.Line.ShouldBeEmpty();
        await estimate.UpdateAsync(null, [row], models);
        estimate.Line.ShouldBeEmpty();

        await estimate.UpdateAsync(profile, [row], models);
        estimate.Line.ShouldBe(text["video.estimate.none"]);
        estimate.Tip.ShouldBeEmpty();
    }

    [AvaloniaFact]
    public async Task TheLastLineCopiesNothingWithoutACreditAndAnUnreadableRecordClearsIt()
    {
        using var h = new DesktopHarness();
        var last = new VideoLastResultViewModel(new FailingFiles(), h.Get<IWindowHost>(), new FakeActivity(), h.Get<IAppText>(),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<VideoLastResultViewModel>.Instance);

        await last.CopyAttributionCommand.ExecuteAsync(null);
        await last.ShowAttributionAsync(new VideoRecord { Title = "Walls" });

        last.Attribution.ShouldBeEmpty();
        last.HasAttribution.ShouldBeFalse();
    }

    [AvaloniaFact]
    public async Task ARunRefusesAnEmptyQueueAndAMissingChoiceOnThePagesLine()
    {
        using var h = new DesktopHarness();
        var text = h.Get<IAppText>();
        var activity = new FakeActivity();
        var run = new VideoQueueRun(h.Get<IVideoItemProducer>(), h.Get<IVideoPreparation>(), h.Get<IVideoQueueRunner>(), h.Get<IVideoOutcomeReport>(),
            h.Get<IVideoPipeline>(), activity, text, Microsoft.Extensions.Logging.Abstractions.NullLogger<VideoQueueRun>.Instance, h.Get<IQueueDirectionCheck>());
        var store = new FakeQueueStore();
        var host = new FakeHost(new VideoQueueListViewModel(store, h.Get<IVideoFailureText>(), text, h.Get<ISceneFormat>()), h.Get<IVideoModelBar>());

        await run.AllAsync(Guid.NewGuid(), null, host, CancellationToken.None);
        host.Status.ShouldBe(text["video.queue.empty"]);

        store.Items.Add(new QueueItem());
        await run.AllAsync(Guid.NewGuid(), "choose a template", host, CancellationToken.None);
        host.Status.ShouldBe("choose a template");
        activity.Lines.Select(l => l.Text).ShouldBe([text["video.queue.empty"], "choose a template"]);
        run.IsRunning(store.Items[0].Id).ShouldBeFalse();
    }

    [AvaloniaFact]
    public async Task TheModelsBarSavesAChangedChoiceInOrderAndTellsThePage()
    {
        using var h = new DesktopHarness();
        var section = new FakeSection();
        var session = new FakeSession { Profile = new Profile { Name = "P" } };
        var bar = new VideoModelBarViewModel(h.Get<StepPickerViewModel>(), [section], session, h.Get<IContentLanguageProvider>(), h.Get<IVideoStepSet>(),
            h.Get<IVideoSettingsProvider>(), h.Get<IAppText>(), h.Get<IChoiceScopes>(), h.Get<TMConcept.Desktop.Shapes.IShapeFilter>(), h.Get<ICoverSwitchViewModel>());
        var told = 0;
        bar.Attach(() =>
        {
            told++;
            return Task.CompletedTask;
        }, work => work());

        section.Change();
        section.Change();
        await bar.Saves;

        section.Saved.ShouldBe([session.Profile.Id, session.Profile.Id]);
        section.Followed.ShouldBe(2);
        told.ShouldBe(2);
        bar.ModelSections.ShouldBe([section]);
        bar.BarSections.ShouldBeEmpty();
        bar.ModelsOpen = true;
        bar.CloseModelsCommand.Execute(null);
        bar.ModelsOpen.ShouldBeFalse();

        session.Profile = null;
        section.Change();
        await bar.Saves;
        told.ShouldBe(2, "nothing is saved without a profile");
    }

    private sealed class FakeQueueStore : IQueueStore
    {
        public List<QueueItem> Items { get; } = [];

        public List<IReadOnlyList<Guid>> Orders { get; } = [];

        public Task<IReadOnlyList<QueueItem>> ListAsync(Guid profileId, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<QueueItem>>(Items.ToList());

        public Task AddAsync(QueueItem item, CancellationToken cancellationToken)
        {
            Items.Add(item);
            return Task.CompletedTask;
        }

        public Task RemoveAsync(Guid id, CancellationToken cancellationToken)
        {
            Items.RemoveAll(i => i.Id == id);
            return Task.CompletedTask;
        }

        public Task RecordFailureAsync(Guid id, string code, string detail, decimal spentUsd, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task ReorderAsync(Guid profileId, IReadOnlyList<Guid> ids, CancellationToken cancellationToken)
        {
            Orders.Add(ids);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeActivity : IActivityLog
    {
        public List<(ActivityLevel Level, string Text, string FileText)> Lines { get; } = [];

        public void Add(ActivityLevel level, string text) => Lines.Add((level, text, text));

        public void Add(ActivityLevel level, string text, string fileText) => Lines.Add((level, text, fileText));
    }

    private sealed class FakeNotifier : INotifier
    {
        public List<AppNotification> Sent { get; } = [];

        public void Notify(AppNotification notification) => Sent.Add(notification);
    }

    private sealed class FakeModels : IModelChoices
    {
        public string Status => string.Empty;

        public StepModelRowViewModel? Row(string step) => null;

        public CatalogModel? Model(string step) => null;

        public Task<bool> PrepareAsync(IReadOnlyList<string> needed, string purposeKey, CancellationToken cancellationToken, IReadOnlyList<string>? components = null,
            IReadOnlyList<CatalogModel>? models = null) => Task.FromResult(false);
    }

    private sealed class FailingFiles : IVideoFiles
    {
        public Task<string> AttributionAsync(VideoRecord record) => throw new IOException("gone");

        public string Play(VideoRowViewModel row) => string.Empty;

        public string OpenFolder(VideoRowViewModel row) => string.Empty;
    }

    private sealed class FakeHost(IVideoQueueList queue, IVideoModelBar bar) : IVideoRunHost
    {
        public IVideoModelBar Bar => bar;

        public IVideoQueueList QueueList => queue;

        public IVideoItemRun ItemRun => throw new InvalidOperationException("no video is made in these tests");

        public string Status { get; set; } = string.Empty;

        public Task ReloadAsync() => Task.CompletedTask;
    }

    private sealed class FakeSession : ICurrentProfile
    {
        public event EventHandler? ProfileChanged
        {
            add { }
            remove { }
        }

        public event EventHandler? ProfileWanted
        {
            add { }
            remove { }
        }

        public Profile? Profile { get; set; }

        public bool WorkRunning { get; set; }

        public void AskForProfile()
        {
        }

        public Task SelectProfileAsync(Profile? profile, CancellationToken cancellationToken)
        {
            Profile = profile;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeSection : IVideoChoiceSection
    {
        public event EventHandler? Changed;

        public List<Guid> Saved { get; } = [];

        public int Followed { get; private set; }

        public int Order => 1;

        public VideoChoicePlacement Placement => VideoChoicePlacement.Models;

        public IReadOnlyList<CatalogModel> RequiredModels => [];

        public void Change() => Changed?.Invoke(this, EventArgs.Empty);

        public Task LoadAsync(TMConcept.Core.Profiles.ChoiceScope? scope, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task RefreshAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task SaveAsync(TMConcept.Core.Profiles.ChoiceScope scope, CancellationToken cancellationToken)
        {
            Saved.Add(scope.ProfileId);
            return Task.CompletedTask;
        }

        public void Follow(IVideoSettings? preview) => Followed++;

        public Task ReadAsync(TMConcept.Core.Profiles.ChoiceScope scope, VideoSettingsBuilder builder, CancellationToken cancellationToken) => Task.CompletedTask;

        public void ApplyCurrent(VideoSettingsBuilder builder)
        {
        }
    }
}
