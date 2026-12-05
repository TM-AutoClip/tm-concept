using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using TMConcept.Core.Concepts;
using TMConcept.Core.Frames;
using TMConcept.Core.Profiles;
using TMConcept.Core.Videos;
using TMConcept.Desktop.Concepts;
using TMConcept.Desktop.Startup;
using TMConcept.Desktop.ViewModels;
using TMConcept.Storage.Database;
using TMConcept.Storage.Stores;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// Plan 0.1.91: the "Dikey | Yatay" switch on top of the Concepts, Concept → video and Produced pages. The choice is the profile's last chosen
/// direction (written with the profile, no new column): the lists show that direction's concepts and videos, filtered in memory (nothing is
/// read again), the choice is the same on every page, a new concept and a channel-wide estimate take its direction and length, and the queue
/// keeps every direction (it makes them all).
/// </summary>
public sealed class ShapeSwitchTests
{
    private static readonly CancellationToken None = CancellationToken.None;

    private const string Scenes = "[on screen: walls]\nThe walls held.\n[on screen: ships]\nThe fleet came.";

    private sealed record Started(DesktopHarness H, WatchedConceptStore Concepts, CountingVideoStore Videos, Profile Profile) : IDisposable
    {
        public void Dispose() => H.Dispose();
    }

    /// <summary>The real video store; counts the reads of a profile's videos.</summary>
    private sealed class CountingVideoStore(IVideoStore inner) : IVideoStore
    {
        public int Lists { get; set; }

        public Task<IReadOnlyList<VideoRecord>> ListAsync(Guid profileId, CancellationToken cancellationToken)
        {
            Lists++;
            return inner.ListAsync(profileId, cancellationToken);
        }

        public Task<IReadOnlyList<VideoRecord>> AllAsync(CancellationToken cancellationToken) => inner.AllAsync(cancellationToken);

        public Task<VideoRecord?> GetAsync(Guid id, CancellationToken cancellationToken) => inner.GetAsync(id, cancellationToken);

        public Task AddAsync(VideoRecord video, IReadOnlyList<VideoCost> costs, CancellationToken cancellationToken) => inner.AddAsync(video, costs, cancellationToken);

        public Task<IReadOnlyList<VideoCost>> CostsAsync(Guid videoId, CancellationToken cancellationToken) => inner.CostsAsync(videoId, cancellationToken);

        public Task SetThumbnailAsync(Guid id, string thumbnailName, CancellationToken cancellationToken) => inner.SetThumbnailAsync(id, thumbnailName, cancellationToken);

        public Task SetCoverAsync(Guid id, string coverPath, CoverState state, IReadOnlyList<VideoCost> costs, CancellationToken cancellationToken) =>
            inner.SetCoverAsync(id, coverPath, state, costs, cancellationToken);

        public Task DeleteAsync(Guid id, CancellationToken cancellationToken) => inner.DeleteAsync(id, cancellationToken);
    }

    /// <summary>A profile store whose write fails (the choice must come back).</summary>
    private sealed class FailingProfileStore : IProfileStore
    {
        public Task<IReadOnlyList<Profile>> ListAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<Profile>>([]);

        public Task<Profile?> GetAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult<Profile?>(null);

        public Task SaveAsync(Profile profile, CancellationToken cancellationToken) => throw new IOException("the disk is full");

        public Task SaveFormatAsync(Guid id, VideoFormat format, CancellationToken cancellationToken) => throw new IOException("the disk is full");

        public Task DeleteAsync(Guid id, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private static async Task<Started> StartAsync()
    {
        WatchedConceptStore? concepts = null;
        CountingVideoStore? videos = null;
        var h = new DesktopHarness(s =>
        {
            s.AddSingleton<IConceptStore>(p => concepts = new WatchedConceptStore(new ConceptStore(p.GetRequiredService<ConceptDatabase>())));
            s.AddSingleton<IVideoStore>(p => videos = new CountingVideoStore(new VideoStore(p.GetRequiredService<ConceptDatabase>())));
        });
        await FirstRunTests.CreateAsync(h);
        await h.Get<IAppSession>().LoadAsync(None);
        var profile = new Profile
        {
            Name = "Byzantium", ContentLanguage = ContentLanguages.English, ConceptText = "x", Format = VideoFormat.Vertical, TargetSecondsVertical = 50,
            TargetSecondsHorizontal = 600,
        };
        await h.Get<IProfileStore>().SaveAsync(profile, None);
        await h.Get<IAppSession>().SelectProfileAsync(profile, None);
        h.Get<IConceptStore>();
        h.Get<IVideoStore>();
        return new Started(h, concepts!, videos!, profile);
    }

    private static async Task<Concept> ConceptAsync(Started s, string title, VideoFormat format, ConceptStatus status)
    {
        var concept = new Concept
        {
            ProfileId = s.Profile.Id, Title = title, Summary = "s", Content = Scenes, Language = "en", Status = status, Format = format,
        };
        await s.H.Get<IConceptStore>().AddAsync([concept], None);
        return concept;
    }

    private static Task VideoAsync(Started s, string title, int width, int height) => s.H.Get<IVideoStore>().AddAsync(new VideoRecord
    {
        ProfileId = s.Profile.Id, Title = title, Folder = "Byzantium/" + title + "/v1", FileName = "video.mp4", Width = width, Height = height,
    }, [], None);

    private static async Task UntilAsync(Func<bool> done)
    {
        for (var i = 0; i < 500 && !done(); i++)
        {
            Dispatcher.UIThread.RunJobs();
            await Task.Delay(10);
        }

        done().ShouldBeTrue("waited 5 s");
    }

    private static IFrameShapeOption Option(IFrameShapeSwitchViewModel shape, VideoFormat format) => shape.Options.Single(o => o.Format == format);

    private static string[] Titles(IEnumerable<ConceptCardViewModel> cards) => [.. cards.Select(c => c.Concept.Title)];

    /// <summary>The queue's titles without their number ("#3 Walls" → "Walls").</summary>
    private static string[] QueueTitles(VideoViewModel page) => [.. page.Queue.Select(r => r.Title.Split(' ', 2)[1])];

    private static string[] Titles(IEnumerable<VideoRowViewModel> rows) => [.. rows.Select(r => r.Title).Order(StringComparer.Ordinal)];

    [AvaloniaFact]
    public async Task SwitchingFiltersTheConceptListsAndANewConceptAndTheEstimateTakeTheChosenDirection()
    {
        using var s = await StartAsync();
        await ConceptAsync(s, "Walls", VideoFormat.Vertical, ConceptStatus.New);
        await ConceptAsync(s, "Fleet", VideoFormat.Horizontal, ConceptStatus.New);
        await ConceptAsync(s, "Siege", VideoFormat.Vertical, ConceptStatus.Approved);
        await ConceptAsync(s, "Harbour", VideoFormat.Horizontal, ConceptStatus.Approved);
        var page = s.H.Get<ConceptsViewModel>();
        await page.ActivateAsync();
        var session = s.H.Get<ICurrentProfile>();
        var shapes = s.H.Get<IJobShape>();

        // The buttons are the catalog's shapes, named by their key; the profile's direction is checked.
        page.Shape.Options.Select(o => o.Format).ShouldBe(s.H.Get<IFrameShapeCatalog>().All.Select(f => f.Format));
        page.Shape.Enabled.ShouldBeTrue();
        Option(page.Shape, VideoFormat.Vertical).IsSelected.ShouldBeTrue();
        Option(page.Shape, VideoFormat.Horizontal).IsSelected.ShouldBeFalse();
        Titles(page.NewConcepts).ShouldBe(["Walls"]);
        Titles(page.Approved).ShouldBe(["Siege"]);
        shapes.SecondsOf(new JobShapeSource(session.Profile!, null)).ShouldBe(50);

        // The button's press: the lists follow, the profile keeps the choice (stored), the estimate of a new concept uses the wide length.
        await ((IAsyncRelayCommand)Option(page.Shape, VideoFormat.Horizontal).SelectCommand).ExecuteAsync(null);
        await UntilAsync(() => Titles(page.NewConcepts).SequenceEqual(["Fleet"]));
        Titles(page.Approved).ShouldBe(["Harbour"]);
        Option(page.Shape, VideoFormat.Horizontal).IsSelected.ShouldBeTrue();
        Option(page.Shape, VideoFormat.Vertical).IsSelected.ShouldBeFalse();
        (await s.H.Get<IProfileStore>().GetAsync(s.Profile.Id, None))!.Format.ShouldBe(VideoFormat.Horizontal);
        shapes.FormatOf(new JobShapeSource(session.Profile!, null)).ShouldBe(VideoFormat.Horizontal, "a new concept is written in it");
        shapes.SecondsOf(new JobShapeSource(session.Profile!, null)).ShouldBe(600);

        // A batch arriving from a run keeps to the chosen direction too.
        var lists = s.H.Get<IConceptCardLists>();
        lists.AddNew([
            new Concept { ProfileId = s.Profile.Id, Title = "Tall", Number = 10, Format = VideoFormat.Vertical },
            new Concept { ProfileId = s.Profile.Id, Title = "Wide", Number = 11, Format = VideoFormat.Horizontal },
        ]);
        Titles(lists.New).ShouldBe(["Wide"]);

        // Pressing the checked button again changes nothing and leaves it checked.
        await page.Shape.SelectAsync(VideoFormat.Horizontal);
        Option(page.Shape, VideoFormat.Horizontal).IsSelected.ShouldBeTrue();
        Titles(page.NewConcepts).ShouldBe(["Fleet"]);
    }

    [AvaloniaFact]
    public async Task TheChoiceIsSharedAcrossThePagesWithoutAnyReadAndTheQueueKeepsEveryDirection()
    {
        using var s = await StartAsync();
        await ConceptAsync(s, "Siege", VideoFormat.Vertical, ConceptStatus.Approved);
        await ConceptAsync(s, "Harbour", VideoFormat.Horizontal, ConceptStatus.Approved);
        var walls = await ConceptAsync(s, "Walls", VideoFormat.Vertical, ConceptStatus.Queued);
        var fleet = await ConceptAsync(s, "Fleet", VideoFormat.Horizontal, ConceptStatus.Queued);
        var queue = s.H.Get<IQueueStore>();
        await queue.AddAsync(new QueueItem { ProfileId = s.Profile.Id, ConceptId = walls.Id, Position = 0 }, None);
        await queue.AddAsync(new QueueItem { ProfileId = s.Profile.Id, ConceptId = fleet.Id, Position = 1 }, None);
        await VideoAsync(s, "tall", 1080, 1920);
        await VideoAsync(s, "wide", 1920, 1080);
        await VideoAsync(s, "unsized", 0, 0);

        var concepts = s.H.Get<ConceptsViewModel>();
        var video = s.H.Get<VideoViewModel>();
        var produced = s.H.Get<ProducedViewModel>();
        await concepts.ActivateAsync();
        await video.ActivateAsync();
        await produced.ActivateAsync();
        Titles(video.Approved).ShouldBe(["Siege"]);
        Titles(video.Produced).ShouldBe(["tall", "unsized"], "a record without a size is shown in every direction");
        QueueTitles(video).ShouldBe(["Walls", "Fleet"]);
        Titles(produced.Items).ShouldBe(["tall", "unsized"]);
        produced.Selected = produced.Items.Single(r => r.Title == "tall");
        s.Concepts.Reset();
        s.Videos.Lists = 0;

        // Chosen on the Produced page: every page's switch and lists follow; the queue lists both directions it will make.
        await produced.Shape.SelectAsync(VideoFormat.Horizontal);
        await UntilAsync(() => Titles(concepts.Approved).SequenceEqual(["Harbour"]));
        foreach (var shape in new[] { concepts.Shape, video.Shape, produced.Shape })
        {
            Option(shape, VideoFormat.Horizontal).IsSelected.ShouldBeTrue();
            Option(shape, VideoFormat.Vertical).IsSelected.ShouldBeFalse();
        }

        Titles(video.Approved).ShouldBe(["Harbour"]);
        Titles(video.Produced).ShouldBe(["unsized", "wide"]);
        QueueTitles(video).ShouldBe(["Walls", "Fleet"]);
        Titles(produced.Items).ShouldBe(["unsized", "wide"]);
        produced.Selected.ShouldBeNull("the chosen video is of the other direction");

        // Nothing was read again: the board answered from memory, the made videos from what the pages read.
        foreach (var status in Enum.GetValues<ConceptStatus>())
        {
            s.Concepts.Lists(status).ShouldBe(0, status.ToString());
        }

        s.Concepts.Gets.ShouldBe(0);
        s.Videos.Lists.ShouldBe(0);
    }

    [AvaloniaFact]
    public async Task AFailedWriteKeepsTheOldDirectionAndAnotherProfilesChangeIsNotTold()
    {
        using var s = await StartAsync();
        var failing = new ShapeSelection(new FailingProfileStore(), s.H.Get<IJobShape>(), s.H.Get<IShapeMembership>());
        var told = new List<ShapeSelectionChange>();
        failing.Changed += (_, change) => told.Add(change);

        await Should.ThrowAsync<IOException>(() => failing.SelectAsync(s.Profile, VideoFormat.Horizontal, None));
        s.Profile.Format.ShouldBe(VideoFormat.Vertical);
        told.ShouldBeEmpty();

        // The app's filter tells the pages only about the selected profile.
        var filter = s.H.Get<TMConcept.Desktop.Shapes.IShapeFilter>();
        var heard = 0;
        filter.Changed += (_, _) => heard++;
        var other = new Profile { Name = "Rome", ContentLanguage = ContentLanguages.English, ConceptText = "x" };
        await s.H.Get<IProfileStore>().SaveAsync(other, None);
        await s.H.Get<IShapeSelection>().SelectAsync(other, VideoFormat.Horizontal, None);
        heard.ShouldBe(0);
        await s.H.Get<IShapeSelection>().SelectAsync(s.Profile, VideoFormat.Horizontal, None);
        heard.ShouldBe(1);

        // Without a selected profile nothing is listed and the switch is off.
        await s.H.Get<IAppSession>().SelectProfileAsync(null, None);
        filter.Shows(new Concept { Format = VideoFormat.Horizontal }).ShouldBeFalse();
        s.H.Get<IFrameShapeSwitchViewModel>().Enabled.ShouldBeFalse();
    }

    [AvaloniaFact]
    public async Task TheChoiceWritesOnlyTheDirectionAndNoOtherPageReadsAgainOnItsNextVisit()
    {
        using var s = await StartAsync();
        await ConceptAsync(s, "Siege", VideoFormat.Vertical, ConceptStatus.Approved);
        await VideoAsync(s, "tall", 1080, 1920);
        var concepts = s.H.Get<ConceptsViewModel>();
        var video = s.H.Get<VideoViewModel>();
        var produced = s.H.Get<ProducedViewModel>();
        await concepts.ActivateAsync();
        concepts.Hide();
        await video.ActivateAsync();
        video.Hide();
        await produced.ActivateAsync();
        var settingsTold = 0;
        s.H.Get<IConceptEvents>().SettingsChanged += (_, _) => settingsTold++;

        // An edit of the profile page that was not saved sits on the shared profile object; the switch must not write it.
        s.Profile.TemplateId = "unsaved";
        s.Profile.Name = "Unsaved name";
        s.Videos.Lists = 0;
        await produced.Shape.SelectAsync(VideoFormat.Horizontal);
        settingsTold.ShouldBe(0, "a direction is not a settings write: the pages that keep settings read nothing again");
        var stored = (await s.H.Get<IProfileStore>().GetAsync(s.Profile.Id, None))!;
        stored.Format.ShouldBe(VideoFormat.Horizontal);
        stored.TemplateId.ShouldBeNull("only the direction is written");
        stored.Name.ShouldBe("Byzantium");

        // The video page and the Concepts page come back from memory: the made videos are not read again.
        await video.ActivateAsync();
        await concepts.ActivateAsync();
        for (var i = 0; i < 20; i++)
        {
            Dispatcher.UIThread.RunJobs();
            await Task.Delay(10);
        }

        s.Videos.Lists.ShouldBe(0);
        Titles(concepts.Approved).ShouldBeEmpty();
        Titles(video.Produced).ShouldBeEmpty();
    }

    [AvaloniaFact]
    public async Task AnOpenConceptOfTheHiddenDirectionFollowsOneRuleOnBothPages()
    {
        using var s = await StartAsync();
        await ConceptAsync(s, "Siege", VideoFormat.Vertical, ConceptStatus.Approved);
        await ConceptAsync(s, "Harbour", VideoFormat.Horizontal, ConceptStatus.Approved);
        var walls = await ConceptAsync(s, "Walls", VideoFormat.Vertical, ConceptStatus.Queued);
        await s.H.Get<IQueueStore>().AddAsync(new QueueItem { ProfileId = s.Profile.Id, ConceptId = walls.Id, Position = 0 }, None);
        var video = s.H.Get<VideoViewModel>();
        await video.ActivateAsync();

        // The video page: a wide concept chosen, its unsaved work keeps it open while the tall direction is shown, and back on the wide one
        // the list and the panel hold one object and its row is marked again.
        await video.Shape.SelectAsync(VideoFormat.Horizontal);
        await UntilAsync(() => Titles(video.Approved).SequenceEqual(["Harbour"]));
        var harbour = video.Approved.Single();
        video.SelectedApproved = harbour;
        await UntilAsync(() => ReferenceEquals(video.Detail.Card, harbour));
        await video.Detail.AiEditAsync();
        video.Detail.AiInstruction = "Shorter.";
        video.Detail.Unsaved.ShouldBeTrue();
        await video.Shape.SelectAsync(VideoFormat.Vertical);
        await UntilAsync(() => Titles(video.Approved).SequenceEqual(["Siege"]));
        video.Detail.Card.ShouldBeSameAs(harbour, "unsaved work stays open");
        await video.Shape.SelectAsync(VideoFormat.Horizontal);
        await UntilAsync(() => Titles(video.Approved).SequenceEqual(["Harbour"]));
        video.Approved.Single().ShouldBeSameAs(harbour, "the list and the panel keep one object");
        video.SelectedApproved.ShouldBeSameAs(harbour, "its row is marked again");

        // Without unsaved work the hidden direction's concept closes; a queued one stays open (the queue lists every direction).
        video.Detail.CancelAiEdit();
        video.Detail.Unsaved.ShouldBeFalse();
        await video.Shape.SelectAsync(VideoFormat.Vertical);
        await UntilAsync(() => video.Detail.Card is null);
        video.QueueList.Selected = video.Queue.Single();
        await UntilAsync(() => video.Detail.Card?.Concept.Title == "Walls");
        await video.Shape.SelectAsync(VideoFormat.Horizontal);
        await UntilAsync(() => Titles(video.Approved).SequenceEqual(["Harbour"]));
        video.Detail.Card!.Concept.Title.ShouldBe("Walls");

        // The Concepts page: the same rule.
        var concepts = s.H.Get<ConceptsViewModel>();
        await concepts.ActivateAsync();
        var open = concepts.Approved.Single();
        await concepts.Detail.LoadAsync(open);
        await concepts.Detail.AiEditAsync();
        concepts.Detail.AiInstruction = "Shorter.";
        await concepts.Shape.SelectAsync(VideoFormat.Vertical);
        await UntilAsync(() => Titles(concepts.Approved).SequenceEqual(["Siege"]));
        concepts.Detail.Card.ShouldBeSameAs(open, "unsaved work stays open");
        concepts.Detail.CancelAiEdit();
        await concepts.Detail.LoadAsync(concepts.Approved.Single());
        await concepts.Shape.SelectAsync(VideoFormat.Horizontal);
        await UntilAsync(() => concepts.Detail.Card is null);
        Titles(concepts.Approved).ShouldBe(["Harbour"]);
    }

    [AvaloniaFact]
    public async Task AVideoShowsItsNewestVersionOfTheChosenDirection()
    {
        using var s = await StartAsync();
        var mosaic = await ConceptAsync(s, "Mosaic", VideoFormat.Vertical, ConceptStatus.Produced);
        var made = DateTimeOffset.UtcNow;
        var store = s.H.Get<IVideoStore>();
        await store.AddAsync(new VideoRecord
        {
            ProfileId = s.Profile.Id, ConceptId = mosaic.Id, Title = "Mosaic", Folder = "Byzantium/Mosaic/v1", FileName = "video.mp4", Width = 1080,
            Height = 1920, CreatedAtUtc = made.AddHours(-1),
        }, [], None);
        await store.AddAsync(new VideoRecord
        {
            ProfileId = s.Profile.Id, ConceptId = mosaic.Id, Title = "Mosaic", Folder = "Byzantium/Mosaic/v2", FileName = "video.mp4", Width = 1920,
            Height = 1080, CreatedAtUtc = made,
        }, [], None);
        var video = s.H.Get<VideoViewModel>();
        var produced = s.H.Get<ProducedViewModel>();
        await video.ActivateAsync();
        await produced.ActivateAsync();

        // Tall: the newest version is wide, the video still shows with its newest tall version (filtered before the newest is taken).
        video.Produced.Single().Video.Height.ShouldBe(1920);
        produced.Items.Single().Video.Height.ShouldBe(1920);
        produced.Selected = produced.Items.Single();

        // Wide: its newest wide version; the same video stays chosen on the Produced page.
        await produced.Shape.SelectAsync(VideoFormat.Horizontal);
        await UntilAsync(() => produced.Items.SingleOrDefault()?.Video.Width == 1920);
        video.Produced.Single().Video.Width.ShouldBe(1920);
        produced.Selected.ShouldBeSameAs(produced.Items.Single());
    }
}
