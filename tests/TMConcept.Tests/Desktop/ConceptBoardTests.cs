using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using TMConcept.Core.Concepts;
using TMConcept.Core.Profiles;
using TMConcept.Desktop.Startup;
using TMConcept.Desktop.ViewModels;
using TMConcept.Storage.Database;
using TMConcept.Storage.Stores;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// Slowness 2 (0.1.82): the concept board. A profile's concepts are read once; a change is in memory and told to every page at once,
/// written right behind; a failed write puts it back (told again); every page gets the same concept objects; a background job (the video
/// step) and a write the board only hears of (the generator, a delete from the trash) reach the pages through it, on the window's thread.
/// </summary>
public sealed class ConceptBoardTests
{
    private static readonly CancellationToken None = CancellationToken.None;

    private const string Scenes = "[on screen: walls]\nThe walls held.\n[on screen: ships]\nThe fleet came.";

    private sealed record Watched(DesktopHarness Harness, WatchedConceptStore Concepts) : IDisposable
    {
        public void Dispose() => Harness.Dispose();
    }

    private static Watched Harness()
    {
        WatchedConceptStore? concepts = null;
        var h = new DesktopHarness(s =>
        {
            s.AddSingleton<IConceptStore>(p => concepts = new WatchedConceptStore(new ConceptStore(p.GetRequiredService<ConceptDatabase>())));
            s.AddSingleton<TMConcept.Desktop.Dialogs.IConfirmDialog>(new FakeConfirm());
        });
        h.Get<IConceptStore>();
        return new Watched(h, concepts!);
    }

    private static async Task<Profile> StartAsync(DesktopHarness h)
    {
        await FirstRunTests.CreateAsync(h);
        await h.Get<IAppSession>().LoadAsync(None);
        var profile = new Profile { Name = "Byzantium", ContentLanguage = ContentLanguages.English, ConceptText = "x" };
        await h.Get<IProfileStore>().SaveAsync(profile, None);
        await h.Get<IAppSession>().SelectProfileAsync(profile, None);
        return profile;
    }

    private static async Task<Concept> AddAsync(DesktopHarness h, Profile profile, string title, ConceptStatus status = ConceptStatus.New)
    {
        var concept = new Concept { ProfileId = profile.Id, Title = title, Summary = "s", Content = Scenes, Language = "en", Status = status };
        await h.Get<IConceptStore>().AddAsync([concept], None);
        return concept;
    }

    private static async Task UntilAsync(Func<bool> done)
    {
        for (var i = 0; i < 500 && !done(); i++)
        {
            Dispatcher.UIThread.RunJobs();
            await Task.Delay(10);
        }

        done().ShouldBeTrue("waited 5 s");
    }

    [AvaloniaFact]
    public async Task AChangeIsShownAndToldBeforeItsWriteEndsAndTheProfileIsReadOnce()
    {
        using var w = Harness();
        var h = w.Harness;
        var profile = await StartAsync(h);
        var walls = await AddAsync(h, profile, "Walls");
        var board = h.Get<IConceptBoard>();
        (await board.ListAsync(profile.Id, [ConceptStatus.New], None)).ShouldHaveSingleItem().Id.ShouldBe(walls.Id);
        w.Concepts.Reset();
        var told = new List<ConceptChange>();
        board.Changed += (_, change) => told.Add(change);
        var page = new object();
        w.Concepts.ApprovalGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var write = board.SetStatusAsync([walls.Id], ConceptStatus.Approved, page, None);

        // In memory and told while the write still waits; nothing is read again.
        told.ShouldHaveSingleItem().ShouldBe(new ConceptChange(walls.Id, profile.Id, ConceptStatus.New, ConceptStatus.Approved, page));
        (await board.ListAsync(profile.Id, [ConceptStatus.Approved], None)).ShouldHaveSingleItem().Id.ShouldBe(walls.Id);
        (await board.CountAsync(profile.Id, ConceptStatus.New, None)).ShouldBe(0);
        (await h.Get<IConceptStore>().CountAsync(profile.Id, ConceptStatus.Approved, None)).ShouldBe(0, "the write waits behind the screen");
        w.Concepts.Lists(ConceptStatus.Approved).ShouldBe(0);
        w.Concepts.Lists(ConceptStatus.New).ShouldBe(0);

        w.Concepts.ApprovalGate.SetResult();
        await write;
        (await h.Get<IConceptStore>().CountAsync(profile.Id, ConceptStatus.Approved, None)).ShouldBe(1);
        told.Count.ShouldBe(1, "the store's notice of the board's own write changes nothing");
    }

    [AvaloniaFact]
    public async Task AFailedWritePutsTheConceptBackAndTellsTheTurnBack()
    {
        using var w = Harness();
        var h = w.Harness;
        var profile = await StartAsync(h);
        var walls = await AddAsync(h, profile, "Walls");
        var board = h.Get<IConceptBoard>();
        var shown = (await board.ListAsync(profile.Id, [ConceptStatus.New], None)).Single();
        var told = new List<ConceptChange>();
        board.Changed += (_, change) => told.Add(change);
        w.Concepts.ApprovalFailure = new IOException("the disk is full");

        await Should.ThrowAsync<IOException>(() => board.SetStatusAsync([walls.Id], ConceptStatus.Approved, this, None));

        shown.Status.ShouldBe(ConceptStatus.New);
        shown.DecidedAtUtc.ShouldBeNull("what the change replaced comes back too");
        (await board.ListAsync(profile.Id, [ConceptStatus.New], None)).ShouldHaveSingleItem().ShouldBeSameAs(shown);
        told.Select(c => (c.Old, c.New)).ShouldBe([(ConceptStatus.New, ConceptStatus.Approved), (ConceptStatus.Approved, ConceptStatus.New)]);
        (await h.Get<IConceptStore>().CountAsync(profile.Id, ConceptStatus.New, None)).ShouldBe(1);
    }

    [AvaloniaFact]
    public async Task AnApprovalOnTheConceptsPageIsTheSameCardOnTheVideoPage()
    {
        using var w = Harness();
        var h = w.Harness;
        var profile = await StartAsync(h);
        await AddAsync(h, profile, "Walls");
        var shell = h.Get<ShellViewModel>();
        await shell.StartAsync();
        var video = (await shell.NavigateAsync<VideoViewModel>()).ShouldNotBeNull();
        var concepts = (await shell.NavigateAsync<ConceptsViewModel>()).ShouldNotBeNull();
        var walls = concepts.NewConcepts.Single();
        w.Concepts.Reset();

        await concepts.ApproveRowAsync(walls);
        await shell.NavigateAsync<VideoViewModel>();

        video.Approved.ShouldHaveSingleItem().Concept.ShouldBeSameAs(walls.Concept, "both pages show the board's one concept");
        walls.Concept.Status.ShouldBe(ConceptStatus.Approved);
        w.Concepts.Lists(ConceptStatus.Approved).ShouldBe(0, "the video page filters the board; it reads no list");
    }

    [AvaloniaFact]
    public async Task ABackgroundJobChangesConceptsThroughTheBoardAndThePagesHearItOnTheWindowThread()
    {
        using var w = Harness();
        var h = w.Harness;
        var profile = await StartAsync(h);
        var walls = await AddAsync(h, profile, "Walls", ConceptStatus.Queued);
        var shell = h.Get<ShellViewModel>();
        await shell.StartAsync();
        var trash = (await shell.NavigateAsync<TrashViewModel>()).ShouldNotBeNull();
        (await shell.NavigateAsync<VideoViewModel>()).ShouldNotBeNull();
        var heard = new List<(ConceptChange Change, bool WindowThread)>();
        h.Get<IConceptEvents>().Changed += (_, change) => heard.Add((change, Dispatcher.UIThread.CheckAccess()));
        var step = new object();
        w.Concepts.Reset();

        // The video step marks its concept produced off the window's thread (SaveVideoStep).
        await Task.Run(() => h.Get<IConceptBoard>().SetStatusAsync([walls.Id], ConceptStatus.Produced, step, None));
        await UntilAsync(() => heard.Count == 1);

        heard.Single().Change.ShouldBe(new ConceptChange(walls.Id, profile.Id, ConceptStatus.Queued, ConceptStatus.Produced, step));
        heard.Single().WindowThread.ShouldBeTrue();
        (await h.Get<IConceptStore>().GetAsync(walls.Id, None))!.Status.ShouldBe(ConceptStatus.Produced);

        // A write the board only hears of (the concept generator adds, a delete from the trash): in memory and told, the sender the board.
        var silk = await Task.Run(() => AddAsync(h, profile, "Silk", ConceptStatus.Trashed));
        await UntilAsync(() => heard.Count == 2);
        heard[1].Change.Old.ShouldBeNull();
        heard[1].Change.Source.ShouldBeNull();
        (await h.Get<IConceptBoard>().CountAsync(profile.Id, ConceptStatus.Trashed, None)).ShouldBe(1);
        trash.Shown.ShouldBeFalse();
        await UntilAsync(() => trash.Badge == "1");

        await Task.Run(() => h.Get<IConceptStore>().DeletePermanentlyAsync([silk.Id], None));
        await UntilAsync(() => heard.Count == 3);
        heard[2].Change.Deleted.ShouldBeTrue();
        (await h.Get<IConceptBoard>().CountAsync(profile.Id, ConceptStatus.Trashed, None)).ShouldBe(0);
        w.Concepts.Lists(ConceptStatus.Trashed).ShouldBe(0, "nothing was read again");
    }

    [Fact]
    public void EachPageListensOnlyToTheStatusesItLists()
    {
        var made = new ConceptChange(Guid.NewGuid(), Guid.NewGuid(), ConceptStatus.Queued, ConceptStatus.Produced, null);
        var trashed = made with { Old = ConceptStatus.New, New = ConceptStatus.Trashed };
        var approved = made with { Old = ConceptStatus.New, New = ConceptStatus.Approved };

        made.Concerns(ConceptStatus.Approved, ConceptStatus.Queued).ShouldBeTrue("the video page: a queued concept was made");
        trashed.Concerns(ConceptStatus.Approved, ConceptStatus.Queued).ShouldBeFalse("the video page does not list new or trashed ones");
        trashed.Concerns(ConceptStatus.Trashed).ShouldBeTrue("the trash");
        approved.Concerns(ConceptStatus.Trashed).ShouldBeFalse();
        (made with { New = null }).Deleted.ShouldBeTrue();
    }

    [AvaloniaFact]
    public async Task TwoEqualChangesInFlightEachPutBackTheirOwnAndAFailedWriteLeavesNothingPending()
    {
        // 0.1.82 review: approve, take back and approve again before the first write ended; the first ends, the last one fails.
        using var w = Harness();
        var h = w.Harness;
        var profile = await StartAsync(h);
        var walls = await AddAsync(h, profile, "Walls");
        var board = h.Get<IConceptBoard>();
        var shown = (await board.ListAsync(profile.Id, [ConceptStatus.New], None)).Single();
        var page = new object();

        var approve = board.Apply([walls.Id], ConceptStatus.Approved, page);
        var back = board.Apply([walls.Id], ConceptStatus.New, page);
        var again = board.Apply([walls.Id], ConceptStatus.Approved, page);
        await board.WriteAsync(approve, None);
        await board.WriteAsync(back, None);
        w.Concepts.ApprovalFailure = new IOException("the disk is full");

        await Should.ThrowAsync<IOException>(() => board.WriteAsync(again, None), "the write's own error, nothing else");
        shown.Status.ShouldBe(ConceptStatus.New, "the last write failed: what is saved is shown");
        shown.DecidedAtUtc.ShouldBeNull();

        // Nothing is left pending: a write the board only hears of reaches the concept again.
        await h.Get<IConceptStore>().TrashAsync([walls.Id], TrashReason.Topic, None);
        shown.Status.ShouldBe(ConceptStatus.Trashed);
    }

    [AvaloniaFact]
    public async Task ADeletedProfilesConceptsLeaveTheBoard()
    {
        using var w = Harness();
        var h = w.Harness;
        var profile = await StartAsync(h);
        await AddAsync(h, profile, "Walls");
        var board = h.Get<IConceptBoard>();
        (await board.ListAsync(profile.Id, [ConceptStatus.New], None)).ShouldHaveSingleItem();

        await h.Get<IProfileStore>().DeleteAsync(profile.Id, None);

        (await board.ListAsync(profile.Id, [ConceptStatus.New], None)).ShouldBeEmpty("the profile's list was dropped and is read again");
    }
}
