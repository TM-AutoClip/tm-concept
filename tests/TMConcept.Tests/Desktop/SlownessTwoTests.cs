using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using TMConcept.Core.Chat;
using TMConcept.Core.Concepts;
using TMConcept.Core.Engines;
using TMConcept.Core.Keys;
using TMConcept.Core.Media;
using TMConcept.Core.Models;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Profiles;
using TMConcept.Core.Styles;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Startup;
using TMConcept.Desktop.ViewModels;
using TMConcept.Desktop.Videos;
using TMConcept.Desktop.Views;
using TMConcept.Storage.Database;
using TMConcept.Storage.Stores;
using TMConcept.Tests.Providers;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// Slowness 2 (0.1.82) beside the concept board: the video page's estimate reads the queued concepts in one query (B3c), the page reads
/// once per profile and again only after a settings write (B5), the own music file is probed once per file and change (B5), the detail
/// text is one block with bold scene runs (B8) and the main window keeps every shown page's view, switching only which one is visible (B7).
/// </summary>
public sealed class SlownessTwoTests
{
    private static readonly CancellationToken None = CancellationToken.None;

    private const string Content = "[on screen: a map]\nIn 672 the city was under siege.\n[on screen: burning ships]\nA strange fire burned on the water.";

    private sealed record Watched(DesktopHarness Harness, WatchedConceptStore Concepts, CountingStepModelStore Steps) : IDisposable
    {
        public void Dispose() => Harness.Dispose();
    }

    private static Watched Harness()
    {
        WatchedConceptStore? concepts = null;
        CountingStepModelStore? steps = null;
        var h = new DesktopHarness(s =>
        {
            s.AddSingleton<IChatClientFactory>(new FakeChat());
            s.RemoveAll<IVideoEngine>();
            s.AddSingleton<IVideoEngine>(new VideoPageTests.FakeEngine());
            s.AddSingleton<IMediaTools, VideoPageTests.FakeMedia>();
            s.AddSingleton<IConceptStore>(p => concepts = new WatchedConceptStore(new ConceptStore(p.GetRequiredService<ConceptDatabase>())));
            s.AddSingleton<IStepModelStore>(p => steps = new CountingStepModelStore(new StepModelStore(p.GetRequiredService<ConceptDatabase>())));
        });
        h.Get<IConceptStore>();
        h.Get<IStepModelStore>();
        return new Watched(h, concepts!, steps!);
    }

    /// <summary>A profile with a key, its video code choice, a template and <paramref name="count"/> approved concepts.</summary>
    private static async Task<Profile> PrepareAsync(DesktopHarness h, int count)
    {
        await FirstRunTests.CreateAsync(h);
        await h.Get<IAppSession>().LoadAsync(None);
        var profile = new Profile { Name = "Byzantium", ContentLanguage = ContentLanguages.English, ConceptText = "x" };
        await h.Get<IProfileStore>().SaveAsync(profile, None);
        await h.Get<IAppSession>().SelectProfileAsync(profile, None);
        await h.Get<IApiKeyStore>().SaveAsync(new ApiKey { Provider = "anthropic", Label = "k", Secret = "fake-test-key-video-0123" }, None);
        for (var i = 0; i < count; i++)
        {
            await h.Get<IConceptStore>().AddAsync([new Concept
            {
                ProfileId = profile.Id, Title = "Fire " + i, Summary = "s", Content = Content, Language = "en", Status = ConceptStatus.Approved,
            }], None);
        }

        await h.Get<IStepModelStore>().SaveAsync(new StepModelChoice
        {
            Step = PipelineSteps.VideoCode, ProfileId = profile.Id, Provider = "anthropic", Model = "claude-sonnet-5-5",
        }, None);
        await h.Get<IVideoStyleStore>().SaveAsync(new VideoStyle { Name = "Default" }, None);
        return profile;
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
    public async Task TheEstimateReadsEveryQueuedConceptInOneQuery()
    {
        using var w = Harness();
        var h = w.Harness;
        await PrepareAsync(h, 3);
        var page = h.Get<VideoViewModel>();
        await page.ActivateAsync();
        h.Get<VideoTemplateChoiceViewModel>().SelectedStyle = h.Get<VideoTemplateChoiceViewModel>().Styles.Single();
        foreach (var card in page.Approved.ToList())
        {
            await page.EnqueueAsync(card);
        }

        await UntilAsync(() => page.QueueEstimate.Contains('$', StringComparison.Ordinal));
        w.Concepts.Reset();

        // Another code model: the estimate is made again for the three queued videos.
        var code = page.Picker.Row(PipelineSteps.VideoCode)!;
        code.Selected = code.Options.First(o => o.Model?.Id == "claude-opus-5-5");
        await UntilAsync(() => w.Concepts.Lists(ConceptStatus.Queued) > 0 && page.QueueEstimate.Contains('$', StringComparison.Ordinal));
        await Task.Delay(100);
        Dispatcher.UIThread.RunJobs();

        w.Concepts.Gets.ShouldBe(0, "no read per queue row (B3c)");
        w.Concepts.Lists(ConceptStatus.Queued).ShouldBe(1, "one query with the texts of every queued concept");
        page.QueueEstimateTip.ShouldContain("3");
    }

    [AvaloniaFact]
    public async Task TheVideoPageReadsNothingOnASecondVisitAndReadsItsModelsAgainAfterASettingsWrite()
    {
        using var w = Harness();
        var h = w.Harness;
        await PrepareAsync(h, 2);
        var shell = h.Get<ShellViewModel>();
        await shell.StartAsync();
        var page = (await shell.NavigateAsync<VideoViewModel>()).ShouldNotBeNull();
        page.Approved.Count.ShouldBe(2);
        await shell.NavigateAsync<ConceptsViewModel>();
        w.Concepts.Reset();
        w.Steps.Lists = 0;

        await shell.NavigateAsync<VideoViewModel>();

        w.Concepts.Lists(ConceptStatus.Approved).ShouldBe(0);
        w.Concepts.Lists(ConceptStatus.Queued).ShouldBe(0);
        w.Concepts.Gets.ShouldBe(0);
        w.Steps.Lists.ShouldBe(0, "the models were read for this profile already");
        page.Approved.Count.ShouldBe(2, "the kept lists are on screen");

        // A key saved (a store wrote settings): the models are read again at the next visit.
        await shell.NavigateAsync<ConceptsViewModel>();
        await h.Get<IApiKeyStore>().SaveAsync(new ApiKey { Provider = "openai", Label = "o", Secret = "fake-test-key-video-4567" }, None);
        await shell.NavigateAsync<VideoViewModel>();
        w.Steps.Lists.ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task TheOwnMusicFileIsProbedOncePerFileAndChange()
    {
        var folder = Directory.CreateDirectory(TestFolders.New("music-check-")).FullName;
        try
        {
            var media = new VideoPageTests.FakeMedia();
            var check = new MusicFileCheck(media, NullLogger<MusicFileCheck>.Instance);
            var file = Path.Combine(folder, "mine.mp3");
            await File.WriteAllBytesAsync(file, [1, 2, 3], TestContext.Current.CancellationToken);

            (await check.CheckAsync(file, None)).Exists.ShouldBeTrue();
            (await check.CheckAsync(file, None)).Exists.ShouldBeTrue();
            media.MusicRead.Count.ShouldBe(1, "the second check remembers the answer");

            await File.WriteAllBytesAsync(file, [1, 2, 3, 4], TestContext.Current.CancellationToken);
            File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddMinutes(1));
            await check.CheckAsync(file, None);
            media.MusicRead.Count.ShouldBe(2, "a changed file is read again");

            (await check.CheckAsync(Path.Combine(folder, "gone.mp3"), None)).ShouldBe((false, (bool?)null));
            media.MusicRead.Count.ShouldBe(2);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [AvaloniaFact]
    public async Task TheDetailTextIsOneBlockWithBoldSceneLines()
    {
        using var w = Harness();
        var h = w.Harness;
        var profile = await PrepareAsync(h, 0);
        await h.Get<IConceptStore>().AddAsync([new Concept { ProfileId = profile.Id, Title = "Walls", Summary = "s", Content = Content, Language = "en" }], None);
        var page = h.Get<ConceptsViewModel>();
        await page.ActivateAsync();
        var view = new ConceptDetailView { DataContext = page.Detail };
        var window = new Window { Content = view };
        h.Get<ILanguageResources>().Attach(window.Resources.MergedDictionaries);
        window.Show();

        await page.ChooseAsync(page.NewConcepts.Single());
        var block = view.FindControl<SelectableTextBlock>("TextLines")!;
        await UntilAsync(() => block.Inlines?.OfType<Run>().Count() == 4);

        var runs = block.Inlines!.OfType<Run>().ToList();
        runs.Select(r => r.FontWeight == FontWeight.Bold).ShouldBe([true, false, true, false], "the scene lines are bold");
        runs[1].Text.ShouldBe("In 672 the city was under siege.");
        block.Inlines!.OfType<LineBreak>().Count().ShouldBe(3);
        window.Close();
    }

    [AvaloniaFact]
    public async Task TheMainWindowKeepsEveryShownPageAndOnlyChangesWhichIsVisible()
    {
        using var w = Harness();
        var h = w.Harness;
        await PrepareAsync(h, 1);
        var shell = h.Get<ShellViewModel>();
        var window = new MainWindow { DataContext = shell };
        h.Get<ILanguageResources>().Attach(window.Resources.MergedDictionaries);
        window.Show();
        await shell.StartAsync();
        Dispatcher.UIThread.RunJobs();
        var pages = window.FindControl<Panel>("Pages")!;
        await shell.NavigateAsync<VideoViewModel>();
        Dispatcher.UIThread.RunJobs();
        var videoView = pages.Children.Single(c => c.IsVisible);

        await shell.NavigateAsync<ConceptsViewModel>();
        await shell.NavigateAsync<VideoViewModel>();
        Dispatcher.UIThread.RunJobs();

        pages.Children.Count.ShouldBe(2, "a page's view is built once");
        pages.Children.Count(c => c.IsVisible).ShouldBe(1);
        pages.Children.Single(c => c.IsVisible).ShouldBeSameAs(videoView, "the same view comes back");
        window.Close();
    }

    [AvaloniaFact]
    public void OnlyThePlayerOnScreenOpensTheFullScreenWindow()
    {
        // 0.1.82 review: the video page and the Produced videos page share one player and both views stay in the main window.
        using var w = Harness();
        var player = w.Harness.Get<PlayerViewModel>();
        var video = new VideoPlayerView { DataContext = player };
        var produced = new VideoPlayerView { DataContext = player };
        var hidden = new Panel { Children = { video }, IsVisible = false };
        var shown = new Panel { Children = { produced } };
        var window = new Window { Content = new Panel { Children = { hidden, shown } } };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        player.Fullscreen();
        Dispatcher.UIThread.RunJobs();
        produced.FullscreenOpen.ShouldBeTrue();
        video.FullscreenOpen.ShouldBeFalse("one window, from the page on screen");

        player.Fullscreen();
        Dispatcher.UIThread.RunJobs();
        produced.FullscreenOpen.ShouldBeFalse("the second press closes it");

        // The other page shown: its view opens it.
        (hidden.IsVisible, shown.IsVisible) = (true, false);
        player.Fullscreen();
        Dispatcher.UIThread.RunJobs();
        video.FullscreenOpen.ShouldBeTrue();
        produced.FullscreenOpen.ShouldBeFalse();
        player.Fullscreen();
        Dispatcher.UIThread.RunJobs();
        window.Close();
    }

    [AvaloniaFact]
    public async Task AChoiceMadeOnTheVideoPageDoesNotMakeItReadItsModelsAgain()
    {
        using var w = Harness();
        var h = w.Harness;
        var profile = await PrepareAsync(h, 1);
        var shell = h.Get<ShellViewModel>();
        await shell.StartAsync();
        await shell.NavigateAsync<VideoViewModel>();
        var templates = h.Get<VideoTemplateChoiceViewModel>();
        var style = templates.Styles.Single();
        templates.SelectedStyle = null;
        templates.SelectedStyle = style;
        var store = h.Get<IProfileChoiceStore<TemplateChoice>>();
        for (var i = 0; i < 500 && (await store.GetAsync(profile.Scope(), None)).TemplateId != style.Id; i++)
        {
            Dispatcher.UIThread.RunJobs();
            await Task.Delay(10);
        }

        (await store.GetAsync(profile.Scope(), None)).TemplateId.ShouldBe(style.Id);
        await shell.NavigateAsync<ConceptsViewModel>();
        w.Steps.Lists = 0;

        await shell.NavigateAsync<VideoViewModel>();

        w.Steps.Lists.ShouldBe(0, "the page's own choice is not a settings change");
    }

    [AvaloniaFact]
    public async Task AnApprovalHeardWhileTheQueueRunsIsListedWhenTheVideoPageIsShownAgain()
    {
        using var w = Harness();
        var h = w.Harness;
        var profile = await PrepareAsync(h, 1);
        var fresh = new Concept { ProfileId = profile.Id, Title = "Chain", Summary = "s", Content = Content, Language = "en" };
        await h.Get<IConceptStore>().AddAsync([fresh], None);
        var shell = h.Get<ShellViewModel>();
        await shell.StartAsync();
        var page = (await shell.NavigateAsync<VideoViewModel>()).ShouldNotBeNull();
        page.Approved.Count.ShouldBe(1);
        var concepts = (await shell.NavigateAsync<ConceptsViewModel>()).ShouldNotBeNull();

        // The queue runs (0.1.82 review): an approval made on the concepts page is still heard and marked.
        page.Busy = true;
        await h.Get<IConceptBoard>().SetStatusAsync([fresh.Id], ConceptStatus.Approved, concepts, None);
        Dispatcher.UIThread.RunJobs();
        await shell.NavigateAsync<VideoViewModel>();
        await UntilAsync(() => page.Approved.Count == 2);
        page.Busy = false;
    }
}
