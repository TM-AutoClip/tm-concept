using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Shouldly;
using TMConcept.Core.Concepts;
using TMConcept.Core.Diagnostics;
using TMConcept.Core.Keys;
using TMConcept.Core.Models;
using TMConcept.Core.Profiles;
using TMConcept.Desktop.Concepts;
using TMConcept.Desktop.Startup;
using TMConcept.Desktop.ViewModels;
using TMConcept.Storage.Database;
using TMConcept.Storage.Stores;
using TMConcept.Tests.Documents;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// Slowness 1 (0.1.80, the developer's decisions of the slowness report): the screen first and the database write right behind it (no
/// delayed or periodic write); a failed approval write puts the card back with a line on the page and an Error in the log; a hidden page only
/// marks itself stale and reads when it is shown; a profile change loads the open page only; settings count as changed only when a store
/// wrote them; the new timing steps reach the step timer.
/// </summary>
public sealed class ScreenFirstTests
{
    private static readonly CancellationToken None = CancellationToken.None;

    // A concept with whole scenes (approving one without them asks first).
    private const string Scenes = "[on screen: walls]\nThe walls held.\n[on screen: ships]\nThe fleet came.";

    private sealed record Watched(DesktopHarness Harness, WatchedConceptStore Concepts, CountingStepModelStore Steps,
        RecordingLogger<ConceptActions> Log) : IDisposable
    {
        public void Dispose() => Harness.Dispose();
    }

    private static Watched Harness()
    {
        WatchedConceptStore? concepts = null;
        CountingStepModelStore? steps = null;
        var log = new RecordingLogger<ConceptActions>();
        var h = new DesktopHarness(s =>
        {
            s.AddSingleton<IConceptStore>(p => concepts = new WatchedConceptStore(new ConceptStore(p.GetRequiredService<ConceptDatabase>())));
            s.AddSingleton<IStepModelStore>(p => steps = new CountingStepModelStore(new StepModelStore(p.GetRequiredService<ConceptDatabase>())));
            s.AddSingleton<ILogger<ConceptActions>>(log);
            s.AddSingleton<TMConcept.Desktop.Dialogs.IConfirmDialog>(new FakeConfirm());
        });
        h.Get<IConceptStore>();
        h.Get<IStepModelStore>();
        return new Watched(h, concepts!, steps!, log);
    }

    private static async Task<Profile> StartAsync(DesktopHarness h, string name = "Byzantium")
    {
        await FirstRunTests.CreateAsync(h);
        await h.Get<IAppSession>().LoadAsync(None);
        return await ProfileAsync(h, name, select: true);
    }

    private static async Task<Profile> ProfileAsync(DesktopHarness h, string name, bool select)
    {
        var profile = new Profile { Name = name, ContentLanguage = ContentLanguages.English, ConceptText = "x" };
        await h.Get<IProfileStore>().SaveAsync(profile, None);
        if (select)
        {
            await h.Get<IAppSession>().SelectProfileAsync(profile, None);
        }

        return profile;
    }

    private static Task AddAsync(DesktopHarness h, Profile profile, string title, ConceptStatus status = ConceptStatus.New) =>
        h.Get<IConceptStore>().AddAsync([new Concept { ProfileId = profile.Id, Title = title, Summary = "s", Content = Scenes, Language = "en", Status = status }], None);

    private static async Task UntilAsync(Func<bool> done)
    {
        for (var i = 0; i < 500 && !done(); i++)
        {
            Dispatcher.UIThread.RunJobs();
            await Task.Delay(10);
        }

        done().ShouldBeTrue("waited 5 s");
    }

    private static async Task UntilAsync(Func<Task<bool>> done)
    {
        for (var i = 0; i < 500 && !await done(); i++)
        {
            Dispatcher.UIThread.RunJobs();
            await Task.Delay(10);
        }

        (await done()).ShouldBeTrue("waited 5 s");
    }

    [AvaloniaFact]
    public async Task AnApprovalIsOnScreenBeforeItsWriteAndTheWriteFollowsAtOnce()
    {
        using var w = Harness();
        var h = w.Harness;
        var profile = await StartAsync(h);
        await AddAsync(h, profile, "Walls");
        var page = h.Get<ConceptsViewModel>();
        await page.ActivateAsync();
        var walls = page.NewConcepts.Single();
        var approveBefore = StepTimer.Process.Total(ConceptActions.ApproveStep);
        var writeBefore = StepTimer.Process.Total("concepts.approve.write");
        w.Concepts.ApprovalGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        w.Concepts.Reset();

        await page.ApproveRowAsync(walls);

        // On screen while the write still waits: "Approved" is open with the concept chosen and shown in the panel.
        page.ShowApproved.ShouldBeTrue();
        page.SelectedApproved.ShouldBeSameAs(walls);
        page.Detail.Card.ShouldBeSameAs(walls);
        (await h.Get<IConceptStore>().CountAsync(profile.Id, ConceptStatus.Approved, None)).ShouldBe(0, "the write waits behind the screen");
        w.Concepts.Gets.ShouldBe(1, "the text is read once (for the scene check); the panel shows it without a second read");
        StepTimer.Process.Total(ConceptActions.ApproveStep).ShouldBeGreaterThan(approveBefore, "concepts.approve ends at the first frame");

        // The write was already started: it ends as soon as the store lets it.
        w.Concepts.ApprovalGate.SetResult();
        await UntilAsync(async () => await h.Get<IConceptStore>().CountAsync(profile.Id, ConceptStatus.Approved, None) == 1);
        await UntilAsync(() => StepTimer.Process.Total("concepts.approve.write") > writeBefore);
        page.Approved.ShouldContain(walls);
        page.Status.ShouldBeEmpty();
    }

    [AvaloniaFact]
    public async Task AFailedApprovalWritePutsTheCardBackWithALineOnThePageAndAnError()
    {
        using var w = Harness();
        var h = w.Harness;
        var profile = await StartAsync(h);
        await AddAsync(h, profile, "Walls");
        await AddAsync(h, profile, "Fleet");
        var page = h.Get<ConceptsViewModel>();
        await page.ActivateAsync();
        w.Concepts.ApprovalFailure = new IOException("the disk is full");

        // A row's Approve: shown at once, back among the new ones when the write fails.
        var walls = page.NewConcepts.Single(c => c.Concept.Title == "Walls");
        await page.ApproveRowAsync(walls);
        await UntilAsync(() => page.NewConcepts.Contains(walls));
        page.Approved.ShouldNotContain(walls);
        page.ShowApproved.ShouldBeFalse("the list it went back to is shown");
        walls.Concept.Status.ShouldBe(ConceptStatus.New);
        page.Status.ShouldContain("the disk is full");
        page.Status.ShouldContain("Walls");
        w.Log.Lines.ShouldContain(l => l.StartsWith("Error: The approval of a concept could not be saved", StringComparison.Ordinal));

        // The panel's Approve: the same, the reason under the concept.
        var fleet = page.NewConcepts.Single(c => c.Concept.Title == "Fleet");
        await page.ChooseAsync(fleet);
        await page.Detail.ApproveAsync();
        await UntilAsync(() => page.NewConcepts.Contains(fleet) && page.Detail.Notice.Length > 0);
        page.Approved.ShouldNotContain(fleet);
        page.Detail.Notice.ShouldContain("the disk is full");
        (await h.Get<IConceptStore>().CountAsync(profile.Id, ConceptStatus.Approved, None)).ShouldBe(0);
        (await h.Get<IConceptStore>().CountAsync(profile.Id, ConceptStatus.New, None)).ShouldBe(2);
    }

    [AvaloniaFact]
    public async Task AFailedApprovalWriteKeepsWhatTheUserTypedMeanwhile()
    {
        // 0.1.80 (review): the card shows approved before its write ends, so the editor can be opened meanwhile; the failed write puts
        // the card back but throws nothing typed away.
        using var w = Harness();
        var h = w.Harness;
        var profile = await StartAsync(h);
        await AddAsync(h, profile, "Walls");
        var page = h.Get<ConceptsViewModel>();
        await page.ActivateAsync();
        var walls = page.NewConcepts.Single();
        w.Concepts.ApprovalGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        w.Concepts.ApprovalFailure = new IOException("the disk is full");

        await page.ApproveRowAsync(walls);
        page.Detail.Card.ShouldBeSameAs(walls);
        await page.Detail.EditAsync();
        page.Detail.Editor.EditText = Scenes + "\nMy own line.";
        w.Concepts.ApprovalGate.SetResult();

        await UntilAsync(() => page.NewConcepts.Contains(walls));
        page.Status.ShouldContain("the disk is full");
        walls.Concept.Status.ShouldBe(ConceptStatus.New);
        page.Detail.IsEditing.ShouldBeTrue("the editor stays open");
        page.Detail.Editor.EditText.ShouldEndWith("My own line.");
        page.Detail.Unsaved.ShouldBeTrue();
    }

    [AvaloniaFact]
    public async Task AnApprovalThatCouldNotBeShownLeavesNoMarkAndWritesNothing()
    {
        // 0.1.80 (review): showing it failed before its write started; a later list does not keep it approved.
        using var w = Harness();
        var h = w.Harness;
        var profile = await StartAsync(h);
        await AddAsync(h, profile, "Walls");
        var actions = h.Get<IConceptActions>();
        var walls = (await actions.ListAsync(profile.Id)).New.Single();
        var restored = new List<ConceptStatus>();

        var start = await actions.ApproveAsync(walls, new object(), () => throw new InvalidOperationException("the panel broke"),
            (status, line) => restored.Add(status));

        (await start.Written).ShouldBeFalse();
        restored.ShouldHaveSingleItem().ShouldBe(ConceptStatus.New);
        walls.Status.ShouldBe(ConceptStatus.New);
        (await actions.ListAsync(profile.Id)).New.ShouldHaveSingleItem().Id.ShouldBe(walls.Id);
        (await h.Get<IConceptStore>().CountAsync(profile.Id, ConceptStatus.Approved, None)).ShouldBe(0);
        w.Log.Lines.ShouldContain(l => l.StartsWith("Error: An approved concept could not be shown", StringComparison.Ordinal));
    }

    [AvaloniaFact]
    public async Task AHiddenPageDoesNotReadOnAChangeAndReadsWhenItIsShown()
    {
        using var w = Harness();
        var h = w.Harness;
        var profile = await StartAsync(h);
        await AddAsync(h, profile, "Old", ConceptStatus.Trashed);
        var shell = h.Get<ShellViewModel>();
        await shell.StartAsync();

        // Both pages were shown once (they listen from then on), then the concepts page is open again.
        var trash = (await shell.NavigateAsync<TrashViewModel>()).ShouldNotBeNull();
        await shell.NavigateAsync<VideoViewModel>();
        await shell.NavigateAsync<ConceptsViewModel>();
        trash.Shown.ShouldBeFalse();
        w.Concepts.Reset();

        // Added elsewhere (the store tells the board, 0.1.82): the hidden pages are only marked, the trash counts its badge from memory.
        await AddAsync(h, profile, "Silk", ConceptStatus.Trashed);

        w.Concepts.Lists(ConceptStatus.Trashed).ShouldBe(0, "the hidden trash only marks itself");
        w.Concepts.Lists(ConceptStatus.Queued).ShouldBe(0, "the hidden video page only marks itself");
        await UntilAsync(() => trash.Badge == "2");
        trash.Items.Count.ShouldBe(1, "the hidden list is not changed");

        await shell.NavigateAsync<TrashViewModel>();
        trash.Items.Count.ShouldBe(2, "read when shown, from the board");
        w.Concepts.Lists(ConceptStatus.Trashed).ShouldBe(0, "the board holds the profile's concepts");
    }

    [AvaloniaFact]
    public async Task AProfileChangeLoadsOnlyTheOpenPage()
    {
        using var w = Harness();
        var h = w.Harness;
        var first = await StartAsync(h);
        var second = await ProfileAsync(h, "Ottomans", select: false);
        await AddAsync(h, second, "Tulips");
        await AddAsync(h, second, "Old", ConceptStatus.Trashed);
        var shell = h.Get<ShellViewModel>();
        await shell.StartAsync();
        var trash = (await shell.NavigateAsync<TrashViewModel>()).ShouldNotBeNull();
        var video = (await shell.NavigateAsync<VideoViewModel>()).ShouldNotBeNull();
        var page = (await shell.NavigateAsync<ConceptsViewModel>()).ShouldNotBeNull();
        w.Concepts.Reset();

        shell.SelectedProfile = shell.Profiles.Single(p => p.Id == second.Id);
        await UntilAsync(() => page.NewConcepts.Any(c => c.Concept.Title == "Tulips"));

        // The open page reads the profile's list once for the board (0.1.82); the hidden pages read nothing of their own.
        w.Concepts.Lists(ConceptStatus.Trashed).ShouldBe(1, "the board's one read of the new profile");
        w.Concepts.Lists(ConceptStatus.Queued).ShouldBe(1);
        trash.ProfileStale.ShouldBeTrue();
        video.ProfileStale.ShouldBeTrue();
        page.ProfileStale.ShouldBeFalse();
        await UntilAsync(() => trash.Badge == "1");

        await shell.NavigateAsync<TrashViewModel>();
        trash.ProfileStale.ShouldBeFalse();
        trash.Items.ShouldHaveSingleItem().Concept.Title.ShouldBe("Old");
        w.Concepts.Lists(ConceptStatus.Trashed).ShouldBe(1, "shown from the board");
        first.Id.ShouldNotBe(second.Id);
    }

    [AvaloniaFact]
    public async Task SettingsCountAsChangedOnlyWhenAStoreWroteThem()
    {
        using var w = Harness();
        var h = w.Harness;
        await StartAsync(h);
        var shell = h.Get<ShellViewModel>();
        await shell.StartAsync();
        var told = 0;
        h.Get<IConceptEvents>().SettingsChanged += (_, _) => Interlocked.Increment(ref told);

        // Only looked: nothing is told, the model bar is not read again.
        await shell.NavigateAsync<SettingsViewModel>();
        await shell.NavigateAsync<ProfileViewModel>();
        w.Steps.Lists = 0;
        await shell.NavigateAsync<ConceptsViewModel>();
        told.ShouldBe(0, "leaving the settings and the profile without a write tells nothing");
        w.Steps.Lists.ShouldBe(0);

        // A key saved (anywhere): told once, and the bar is read again at the next visit.
        await shell.NavigateAsync<SettingsViewModel>();
        await h.Get<IApiKeyStore>().SaveAsync(new ApiKey { Provider = "anthropic", Label = "mine", Secret = "test-only-key" }, None);
        told.ShouldBe(1);
        await shell.NavigateAsync<ConceptsViewModel>();
        w.Steps.Lists.ShouldBe(1);
    }

    [AvaloniaFact]
    public async Task APageChangeWritesItsFirstFrameTime()
    {
        using var w = Harness();
        var h = w.Harness;
        await StartAsync(h);
        var shell = h.Get<ShellViewModel>();
        await shell.StartAsync();
        var before = StepTimer.Process.Total("page.trash.rendered");

        await shell.NavigateAsync<TrashViewModel>();

        await UntilAsync(() => StepTimer.Process.Total("page.trash.rendered") > before);
    }
}
