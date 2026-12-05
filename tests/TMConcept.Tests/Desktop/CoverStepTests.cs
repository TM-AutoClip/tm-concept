using Avalonia.Headless.XUnit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Shouldly;
using SkiaSharp;
using TMConcept.Core.Chat;
using TMConcept.Core.Concepts;
using TMConcept.Core.Covers;
using TMConcept.Core.Engines;
using TMConcept.Core.Images;
using TMConcept.Core.Keys;
using TMConcept.Core.Media;
using TMConcept.Core.Models;
using TMConcept.Core.Paths;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Profiles;
using TMConcept.Core.Videos;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Startup;
using TMConcept.Desktop.ViewModels;
using TMConcept.Tests.Engines;
using TMConcept.Tests.Providers;
using static TMConcept.Tests.Desktop.VideoPageTests;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// Plan 0.1.93, the cover step in the real composition (fake servers, a fake engine and a fake image server only): with a cover text and a
/// cover image model chosen, the saved video gets <c>v1/cover.jpg</c> at the shape's size with its <c>cover.json</c>, the record says so and
/// counts what the cover paid; a cover that cannot be made leaves the video exactly as it is (no throw, its files kept, an error in the log,
/// marked coverless); without cover models nothing is asked and nothing changes. Plan 0.1.94: "Kapak da üret" (off without both cover models
/// of the direction, with the reason; a ticked box can always be turned off; a failed save and a tick while a queue runs are said in the
/// activity panel), read by every video as it starts, and "Kapağı yeniden üret" on the Produced page (only the cover changes; no cover model
/// and a provider's refusal are said in the app's words, the old cover state kept).
/// </summary>
public sealed class CoverStepTests
{
    private static readonly CancellationToken None = CancellationToken.None;

    private static ChatResponse Answer(string text) => new(text, new ChatUsage(500, 0, 0, 300), null, "stop", "r");

    private static string Prompts(int count) => "{\"prompts\":[" + string.Join(",", Enumerable.Range(1, count).Select(i => "{\"scene\":" + i + ",\"prompt\":\"picture " + i + "\"}")) + "]}";

    private static FramePixels Gradient() => new(16, 8, Enumerable.Range(0, 16 * 8).SelectMany(i => Enumerable.Repeat((byte)((i % 16 * 12) + (i / 16 * 6)), 3)).ToArray());

    private const string Cover = """{"hook":"Fire on water","image_prompt":"a Byzantine ship spraying fire at night","layout":"top","risk_zone":"bottom"}""";

    private static DesktopHarness Harness(FakeChat chat, FakeEngine engine, PictureImages images, Logs logs) => new(s =>
    {
        s.AddSingleton<IChatClientFactory>(chat);
        s.RemoveAll<IVideoEngine>();
        s.AddSingleton<IVideoEngine>(engine);
        s.AddSingleton<IMediaTools, FakeMedia>();
        s.RemoveAll<IImageEngine>();
        s.AddSingleton<IImageEngine>(images);
        s.AddSingleton<ILoggerProvider>(logs);
    });

    private static async Task<(Profile Profile, Concept Concept, ResolvedModel Code)> PrepareAsync(DesktopHarness h, bool cover)
    {
        await FirstRunTests.CreateAsync(h);
        var profile = new Profile { Name = "Byzantium", ContentLanguage = ContentLanguages.English, ConceptText = "Byzantine history." };
        await h.Get<IProfileStore>().SaveAsync(profile, None);
        await h.Get<IAppSession>().SelectProfileAsync(profile, None);
        await h.Get<IApiKeyStore>().SaveAsync(new ApiKey { Provider = "fal", Label = "k", Secret = "fake-test-key-video-4567" }, None);
        await h.Get<IApiKeyStore>().SaveAsync(new ApiKey { Provider = "anthropic", Label = "k", Secret = "fake-test-key-video-0123" }, None);
        var choices = h.Get<IStepModelStore>();
        await choices.SaveAsync(new StepModelChoice { Step = PipelineSteps.Images, ProfileId = profile.Id, Provider = "fal", Model = "fal-ai/flux-2/flash" }, None);
        if (cover)
        {
            // Plan 0.1.94: "Kapak da üret" on (the models alone make no cover).
            h.Get<IAppSession>().Settings.MakeCover = true;
            await choices.SaveAsync(new StepModelChoice { Step = PipelineSteps.CoverText, ProfileId = profile.Id, Provider = "anthropic", Model = "claude-sonnet-5-5" }, None);
            await choices.SaveAsync(new StepModelChoice { Step = PipelineSteps.CoverImage, ProfileId = profile.Id, Provider = "fal", Model = "fal-ai/flux-2/flash" }, None);
        }

        var concept = new Concept
        {
            ProfileId = profile.Id, Title = "Greek fire", Topic = "Byzantine weapons", Summary = "s", Language = "en",
            Content = "[on screen: map]\nThe siege.\n[on screen: ships]\nThe fire.",
        };
        await h.Get<IConceptStore>().AddAsync([concept], None);
        var code = new ResolvedModel(h.Get<IModelCatalog>().Find("anthropic", "claude-sonnet-5-5")!,
            new ApiKey { Provider = "anthropic", Label = "k", Secret = "fake-test-key-video-0123" }, string.Empty);
        ((FakeMedia)h.Get<IMediaTools>()).Pixels = (_, _) => Gradient();
        return (profile, concept, code);
    }

    private static Task<VideoRecord> VideoAsync(DesktopHarness h, Profile profile, Concept concept, ResolvedModel code, List<VideoProgress>? reports = null) =>
        h.Get<IVideoPipeline>().RunAsync(new VideoJob(concept, profile, new VideoOptions { Engine = EngineKind.HyperFrames, Speech = false, Images = ImageSources.Model },
            code), reports is null ? null : new SyncProgress(reports.Add), None);

    [AvaloniaFact]
    public async Task TheSavedVideoGetsItsCoverAtTheShapesSizeAndPaysForIt()
    {
        var engine = new FakeEngine();
        var images = new PictureImages();
        var logs = new Logs();
        var chat = new FakeChat().Answer(_ => Answer(Prompts(2))).Answer(_ => Answer("```js\n" + engine.SampleCode + "\n```")).Answer(_ => Answer(Cover));
        using var h = Harness(chat, engine, images, logs);
        var (profile, concept, code) = await PrepareAsync(h, cover: true);
        var reports = new List<VideoProgress>();

        var record = await VideoAsync(h, profile, concept, code, reports);

        chat.Requests.Count.ShouldBe(3, "image prompts, code, the cover's words");
        chat.Requests[2].System.ShouldBe(CoverPrompt.Instructions);
        chat.Requests[2].User.ShouldContain("Title: Greek fire");
        chat.Requests[2].User.ShouldContain("Topic: Byzantine weapons");
        chat.Requests[2].User.ShouldContain("The siege.");
        var picture = images.Requests.Last();
        picture.Prompt.ShouldBe("a Byzantine ship spraying fire at night, no text");
        (picture.Width, picture.Height).ShouldBe((1080, 1920), "a tall video's cover");

        record.CoverState.ShouldBe(CoverState.Made);
        record.CoverPath.ShouldBe(record.Folder + "/" + VideoFolders.CoverFile);
        var library = h.Get<IAppPaths>().LibraryDirectory;
        using (var cover = SKBitmap.Decode(LibraryPaths.Resolve(library, record.CoverPath)).ShouldNotBeNull())
        {
            (cover.Width, cover.Height).ShouldBe((1080, 1920));
        }

        File.Exists(Path.Combine(LibraryPaths.Resolve(library, record.Folder), VideoFolders.CoverInfoFile)).ShouldBeTrue();
        File.Exists(Path.Combine(LibraryPaths.Resolve(library, record.Folder), CoverMaker.PictureFile)).ShouldBeFalse("the picture without words is deleted");

        var stored = (await h.Get<IVideoStore>().GetAsync(record.Id, None)).ShouldNotBeNull();
        (stored.CoverState, stored.CoverPath).ShouldBe((CoverState.Made, record.CoverPath));
        var costs = await h.Get<IVideoStore>().CostsAsync(record.Id, None);
        costs.Count(c => c.Step == PipelineSteps.CoverText).ShouldBe(1);
        costs.Single(c => c.Step == PipelineSteps.CoverImage).Usd.ShouldBe(0.03m);
        stored.TotalUsd.ShouldBe(record.TotalUsd, "the record in memory and the stored one count the cover the same");
        record.TotalUsd.ShouldBeGreaterThanOrEqualTo(costs.Where(c => c.Step == PipelineSteps.CoverText || c.Step == PipelineSteps.CoverImage).Sum(c => c.Usd),
            "the cover's money is in the video's total");
        reports[0].Plan.ShouldContain(VideoStepKind.Cover, "the cover has its row in the run's plan");
        logs.Errors.ShouldNotContain(e => e.Contains("cover", StringComparison.OrdinalIgnoreCase));
    }

    [AvaloniaFact]
    public async Task ACoverThatCannotBeMadeLeavesTheVideoAsItIs()
    {
        var engine = new FakeEngine();
        var images = new PictureImages();
        var logs = new Logs();
        const string wrong = """{"hook":"this hook has far too many words","image_prompt":"a ship","layout":"top","risk_zone":"bottom"}""";
        var chat = new FakeChat().Answer(_ => Answer(Prompts(2))).Answer(_ => Answer("```js\n" + engine.SampleCode + "\n```"))
            .Answer(_ => Answer(wrong)).Answer(_ => Answer(wrong));
        using var h = Harness(chat, engine, images, logs);
        var (profile, concept, code) = await PrepareAsync(h, cover: true);

        var record = await VideoAsync(h, profile, concept, code);

        chat.Requests.Count.ShouldBe(4, "the cover's words and their one repair");
        images.Requests.Count.ShouldBe(2, "the scenes only: no picture for an unusable cover text");
        record.CoverState.ShouldBe(CoverState.Failed);
        record.CoverPath.ShouldBeEmpty();
        var folder = LibraryPaths.Resolve(h.Get<IAppPaths>().LibraryDirectory, record.Folder);
        File.Exists(Path.Combine(folder, VideoFolders.VideoFile)).ShouldBeTrue("the video stays in the library");
        File.Exists(Path.Combine(folder, VideoFolders.CoverFile)).ShouldBeFalse();
        var stored = (await h.Get<IVideoStore>().GetAsync(record.Id, None)).ShouldNotBeNull();
        stored.CoverState.ShouldBe(CoverState.Failed);
        (await h.Get<IConceptStore>().GetAsync(concept.Id, None))!.Status.ShouldBe(ConceptStatus.Produced, "the video counts as made");
        (await h.Get<IVideoStore>().CostsAsync(record.Id, None)).Count(c => c.Step == PipelineSteps.CoverText).ShouldBe(2, "both paid calls are counted");
        logs.Errors.Where(e => e.Contains("cover", StringComparison.OrdinalIgnoreCase)).ShouldHaveSingleItem().ShouldContain("could not be made");
    }

    [AvaloniaFact]
    public async Task WithoutCoverModelsNothingIsAskedAndTheVideoIsAsBefore()
    {
        var engine = new FakeEngine();
        var images = new PictureImages();
        var chat = new FakeChat().Answer(_ => Answer(Prompts(2))).Answer(_ => Answer("```js\n" + engine.SampleCode + "\n```"));
        using var h = Harness(chat, engine, images, new Logs());
        var (profile, concept, code) = await PrepareAsync(h, cover: false);
        var reports = new List<VideoProgress>();

        var record = await VideoAsync(h, profile, concept, code, reports);

        chat.Requests.Count.ShouldBe(2);
        (record.CoverState, record.CoverPath).ShouldBe((CoverState.None, string.Empty));
        reports[0].Plan.ShouldNotContain(VideoStepKind.Cover);
    }

    [AvaloniaFact]
    public async Task TheBoxIsOffWithoutBothCoverModelsAndSaysWhichIsMissing()
    {
        using var h = Harness(new FakeChat(), new FakeEngine(), new PictureImages(), new Logs());
        var (profile, _, _) = await PrepareAsync(h, cover: false);
        await h.Get<IStepModelStore>().SaveAsync(new StepModelChoice
        {
            Step = PipelineSteps.CoverText, ProfileId = profile.Id, Provider = "anthropic", Model = "claude-sonnet-5-5",
        }, None);
        var page = h.Get<VideoViewModel>();
        await page.ActivateAsync();
        var box = page.Bar.Cover;
        var text = h.Get<IAppText>();
        var view = new TMConcept.Desktop.Views.VideoView { DataContext = page };
        var window = new Avalonia.Controls.Window { Content = view, Width = 1280, Height = 720 };
        h.Get<ILanguageResources>().Attach(window.Resources.MergedDictionaries);
        window.Show();
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        var check = Named<Avalonia.Controls.CheckBox>(view, "MakeCoverBox");

        // Only the cover text is chosen: off to the touch, and it names the cover picture alone.
        box.CanMake.ShouldBeFalse();
        box.Reason.ShouldBe(text.Format("video.cover.missing", text["steps.short." + PipelineSteps.CoverImage]));
        check.IsEnabled.ShouldBeFalse();
        box.ReasonShown.ShouldBeFalse("a user who makes no covers is not told about them under the header");

        // The setting is on (an earlier session) but the direction lacks a model: the line under the header says why nothing is made.
        h.Get<IAppSession>().Settings.MakeCover = true;
        await h.Get<IAppSession>().SaveAsync(h.Get<IAppSession>().Settings, None);
        box.ReasonShown.ShouldBeTrue();
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        Named<Avalonia.Controls.TextBlock>(view, "CoverReason").IsVisible.ShouldBeTrue();

        // Both chosen: the box can be changed, and a change is the app's setting at once (the next video reads it).
        await h.Get<IStepModelStore>().SaveAsync(new StepModelChoice
        {
            Step = PipelineSteps.CoverImage, ProfileId = profile.Id, Provider = "fal", Model = "fal-ai/flux-2/flash",
        }, None);
        await page.Bar.LoadAsync();
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        (box.CanMake, box.Reason, box.ReasonShown).ShouldBe((true, string.Empty, false));
        check.IsEnabled.ShouldBeTrue();
        check.IsChecked = false;
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        h.Get<ICoverSwitch>().On.ShouldBeFalse();
        await ((CoverSwitchViewModel)box).Saving;
        (await h.Get<TMConcept.Core.Settings.ISettingsStore>().GetAsync(None)).MakeCover.ShouldBeFalse("the box is kept for the next start");
        window.Close();
    }

    [AvaloniaFact]
    public async Task AChangeOfTheBoxWhileAVideoIsMadeReachesTheNextVideo()
    {
        var engine = new FakeEngine();
        var images = new PictureImages();
        IAppSession? session = null;
        var chat = new FakeChat().Answer(_ => Answer(Prompts(2)))
            .Answer(_ =>
            {
                // Turned off while the first video is made (its code call runs): that video read the box when it started.
                session!.Settings.MakeCover = false;
                return Answer("```js\n" + engine.SampleCode + "\n```");
            })
            .Answer(_ => Answer(Cover)).Answer(_ => Answer(Prompts(2))).Answer(_ => Answer("```js\n" + engine.SampleCode + "\n```"));
        using var h = Harness(chat, engine, images, new Logs());
        session = h.Get<IAppSession>();
        var (profile, concept, code) = await PrepareAsync(h, cover: true);
        var next = new Concept
        {
            ProfileId = profile.Id, Title = "Theodosian walls", Topic = "Byzantine walls", Summary = "s", Language = "en",
            Content = "[on screen: walls]\nThe walls.\n[on screen: gate]\nThe gate.",
        };
        await h.Get<IConceptStore>().AddAsync([next], None);

        var first = await VideoAsync(h, profile, concept, code);
        var second = await VideoAsync(h, profile, next, code);

        first.CoverState.ShouldBe(CoverState.Made, "the box was on when the first video started");
        second.CoverState.ShouldBe(CoverState.None, "the change reached the next video");
        chat.Requests.Count.ShouldBe(5, "no cover call for the second video");
        images.Requests.Count.ShouldBe(5, "two scene pictures each and one cover");
    }

    [AvaloniaFact]
    public async Task MakingTheCoverAgainChangesOnlyTheCover()
    {
        var engine = new FakeEngine();
        var images = new PictureImages();
        const string again = """{"hook":"Ships on fire","image_prompt":"a burning fleet at dawn","layout":"bottom","risk_zone":"top"}""";
        var chat = new FakeChat().Answer(_ => Answer(Prompts(2))).Answer(_ => Answer("```js\n" + engine.SampleCode + "\n```"))
            .Answer(_ => Answer(Cover)).Answer(_ => Answer(again));
        using var h = Harness(chat, engine, images, new Logs());
        var (profile, concept, code) = await PrepareAsync(h, cover: true);
        var record = await VideoAsync(h, profile, concept, code);
        var library = h.Get<IAppPaths>().LibraryDirectory;
        var folder = LibraryPaths.Resolve(library, record.Folder);
        var cover = LibraryPaths.Resolve(library, record.CoverPath);
        var oldCover = await File.ReadAllBytesAsync(cover);
        var video = await File.ReadAllBytesAsync(Path.Combine(folder, VideoFolders.VideoFile));
        var filesBefore = Directory.GetFiles(folder, "*", SearchOption.AllDirectories).Select(Path.GetFileName).Order(StringComparer.Ordinal).ToList();
        var before = (await h.Get<IVideoStore>().GetAsync(record.Id, None)).ShouldNotBeNull();

        // "Kapağı yeniden üret" on the Produced page, with the shown version.
        var page = h.Get<ProducedViewModel>();
        await page.ActivateAsync();
        page.Selected = page.Items.Single();
        page.Cover.HasCover.ShouldBeTrue();
        page.Cover.Preview.ShouldBe(cover);
        await page.Cover.RemakeCommand.ExecuteAsync(null);

        var appText = h.Get<IAppText>();
        var paid = (await h.Get<IVideoStore>().GetAsync(record.Id, None))!.TotalUsd - before.TotalUsd;
        page.Cover.Status.ShouldBe(appText["produced.cover.done"] + " " + appText.Format("cost.exact", appText.Usd(paid)), "what the new cover paid is said");
        page.Cover.Preview.ShouldBe(cover, "the new cover is in the old one's place");
        chat.Requests.Count.ShouldBe(4, "one more call: the cover's words only");
        chat.Requests[3].User.ShouldContain("The siege.", Case.Sensitive, "the version's narration is what the cover is written from");
        images.Requests.Count.ShouldBe(4, "the two scenes, the first cover and the new one: no scene is drawn again");
        (await File.ReadAllBytesAsync(cover)).ShouldNotBe(oldCover, "the cover changed");
        (await File.ReadAllBytesAsync(Path.Combine(folder, VideoFolders.VideoFile))).ShouldBe(video, "the video did not");
        Directory.GetFiles(folder, "*", SearchOption.AllDirectories).Select(Path.GetFileName).Order(StringComparer.Ordinal).ToList()
            .ShouldBe(filesBefore, "the old cover is replaced for good, no intermediate file is left");
        (await File.ReadAllTextAsync(Path.Combine(folder, VideoFolders.CoverInfoFile))).ShouldContain("Ships on fire");

        var after = (await h.Get<IVideoStore>().GetAsync(record.Id, None)).ShouldNotBeNull();
        (after.CoverPath, after.CoverState).ShouldBe((before.CoverPath, CoverState.Made));
        (after.Title, after.Folder, after.FileName, after.ThumbnailName, after.DurationMs, after.Width, after.Height, after.SettingsJson, after.Warnings)
            .ShouldBe((before.Title, before.Folder, before.FileName, before.ThumbnailName, before.DurationMs, before.Width, before.Height, before.SettingsJson,
                before.Warnings));
        var costs = await h.Get<IVideoStore>().CostsAsync(record.Id, None);
        costs.Count(c => c.Step == PipelineSteps.CoverText).ShouldBe(2);
        costs.Count(c => c.Step == PipelineSteps.CoverImage).ShouldBe(2);
        after.TotalUsd.ShouldBe(before.TotalUsd + 0.03m + costs.First(c => c.Step == PipelineSteps.CoverText).Usd,
            "the new cover's money is added (both cover calls answer the same size, so they cost the same)");
    }

    [AvaloniaFact]
    public async Task ATickedBoxCanAlwaysBeTurnedOffEvenWithoutCoverModels()
    {
        using var h = Harness(new FakeChat(), new FakeEngine(), new PictureImages(), new Logs());
        await PrepareAsync(h, cover: false);
        var session = h.Get<IAppSession>();
        session.Settings.MakeCover = true;
        await session.SaveAsync(session.Settings, None);
        var page = h.Get<VideoViewModel>();
        await page.ActivateAsync();
        var box = page.Bar.Cover;
        var view = new TMConcept.Desktop.Views.VideoView { DataContext = page };
        var window = new Avalonia.Controls.Window { Content = view, Width = 1280, Height = 720 };
        h.Get<ILanguageResources>().Attach(window.Resources.MergedDictionaries);
        window.Show();
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        var check = Named<Avalonia.Controls.CheckBox>(view, "MakeCoverBox");

        // Ticked in an earlier session, no cover model in this direction: it cannot make covers, but it is never locked on.
        (box.CanMake, box.CanToggle, box.ReasonShown).ShouldBe((false, true, true));
        check.IsEnabled.ShouldBeTrue("turning the box off is never refused");
        check.IsChecked = false;
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        h.Get<ICoverSwitch>().On.ShouldBeFalse();
        (box.CanToggle, box.ReasonShown).ShouldBe((false, false));
        check.IsEnabled.ShouldBeFalse("off and without the models, it cannot be ticked again");
        await ((CoverSwitchViewModel)box).Saving;
        (await h.Get<TMConcept.Core.Settings.ISettingsStore>().GetAsync(None)).MakeCover.ShouldBeFalse();
        window.Close();
    }

    [AvaloniaFact]
    public async Task TheBoxTellsAFailedSaveAndATickWhileAQueueRuns()
    {
        using var h = Harness(new FakeChat(), new FakeEngine(), new PictureImages(), new Logs());
        var text = h.Get<IAppText>();
        var lines = new Lines();
        var session = h.Get<ICurrentProfile>();
        session.WorkRunning = true;
        var box = new CoverSwitchViewModel(new UnsavedSettings(), text, lines, session,
            Microsoft.Extensions.Logging.Abstractions.NullLogger<CoverSwitchViewModel>.Instance);

        box.MakeCover = true;
        await box.Saving;

        box.MakeCover.ShouldBeTrue("the box keeps its value for this session");
        lines.Items.ShouldBe([(TMConcept.Core.Activity.ActivityLevel.Warning, text["video.cover.unprepared"]),
            (TMConcept.Core.Activity.ActivityLevel.Warning, text["video.cover.save_failed"])], ignoreOrder: true);

        // Off: nothing to make ready; nothing is said but the failed save.
        session.WorkRunning = false;
        box.MakeCover = false;
        await box.Saving;
        lines.Items.Count(l => l.Text == text["video.cover.unprepared"]).ShouldBe(1);
        lines.Items.Count(l => l.Text == text["video.cover.save_failed"]).ShouldBe(2);
    }

    [AvaloniaFact]
    public async Task MakingTheCoverAgainSaysWhyInTheAppsWordsAndKeepsTheOldState()
    {
        var engine = new FakeEngine();
        var images = new PictureImages();
        var chat = new FakeChat().Answer(_ => Answer(Prompts(2))).Answer(_ => Answer("```js\n" + engine.SampleCode + "\n```"))
            .Answer(_ => throw new TMConcept.Core.Providers.ProviderException("401 from the provider") { Code = "auth" });
        using var h = Harness(chat, engine, images, new Logs());
        var (profile, concept, code) = await PrepareAsync(h, cover: false);
        var record = await VideoAsync(h, profile, concept, code);
        var text = h.Get<IAppText>();
        var page = h.Get<ProducedViewModel>();
        await page.ActivateAsync();
        page.Selected = page.Items.Single();
        page.Cover.State.ShouldBe(text["produced.cover.state.none"]);

        // No cover model in the version's direction: asked before anything is made ready or paid.
        (await h.Get<ICoverRemaker>().ReadyAsync(profile, record, None)).ShouldBeFalse();
        await page.Cover.RemakeCommand.ExecuteAsync(null);
        page.Cover.Status.ShouldBe(text["produced.cover.no_models"]);
        chat.Requests.Count.ShouldBe(2, "nothing was asked");

        // Both chosen, the provider refuses the key: its words are the app's (not the provider's English), the record stays as it was.
        var choices = h.Get<IStepModelStore>();
        await choices.SaveAsync(new StepModelChoice { Step = PipelineSteps.CoverText, ProfileId = profile.Id, Provider = "anthropic", Model = "claude-sonnet-5-5" }, None);
        await choices.SaveAsync(new StepModelChoice { Step = PipelineSteps.CoverImage, ProfileId = profile.Id, Provider = "fal", Model = "fal-ai/flux-2/flash" }, None);
        await page.Cover.RemakeCommand.ExecuteAsync(null);

        page.Cover.Status.ShouldBe(text.Format("produced.cover.failed_now", text["provider.fail.auth"]));
        page.Cover.Status.ShouldNotContain("401 from the provider");
        chat.Requests.Count.ShouldBe(3);
        var stored = (await h.Get<IVideoStore>().GetAsync(record.Id, None)).ShouldNotBeNull();
        (stored.CoverState, stored.CoverPath).ShouldBe((CoverState.None, string.Empty), "a failed remake keeps the old state");
        page.Cover.State.ShouldBe(text["produced.cover.state.none"]);
    }

    /// <summary>
    /// Group audit "kapak" (5 Dec 2026): "Kapağı yeniden üret" said nothing while it ran and could be stopped only by closing the window. Now
    /// the panel says the cover is being made and its own cancel button stops it: the old cover file, its record and the video stay as they
    /// were, no intermediate file is left, and what the cover's words paid is said with the cancel.
    /// </summary>
    [AvaloniaFact]
    public async Task MakingTheCoverAgainSaysSoAndItsCancelKeepsTheOldCover()
    {
        var engine = new FakeEngine();
        var images = new PictureImages();
        var chat = new FakeChat().Answer(_ => Answer(Prompts(2))).Answer(_ => Answer("```js\n" + engine.SampleCode + "\n```"))
            .Answer(_ => Answer(Cover)).Answer(_ => Answer(Cover));
        using var h = Harness(chat, engine, images, new Logs());
        var (profile, concept, code) = await PrepareAsync(h, cover: true);
        var record = await VideoAsync(h, profile, concept, code);
        var library = h.Get<IAppPaths>().LibraryDirectory;
        var folder = LibraryPaths.Resolve(library, record.Folder);
        var cover = LibraryPaths.Resolve(library, record.CoverPath);
        var oldCover = await File.ReadAllBytesAsync(cover);
        var filesBefore = Directory.GetFiles(folder, "*", SearchOption.AllDirectories).Select(Path.GetFileName).Order(StringComparer.Ordinal).ToList();
        var drawing = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        images.Before = async token =>
        {
            drawing.TrySetResult();
            await Task.Delay(Timeout.Infinite, token).ConfigureAwait(false);
        };
        var text = h.Get<IAppText>();
        var page = h.Get<ProducedViewModel>();
        await page.ActivateAsync();
        page.Selected = page.Items.Single();

        var remake = page.Cover.RemakeCommand.ExecuteAsync(null);
        await drawing.Task.WaitAsync(TimeSpan.FromSeconds(30));
        page.Cover.Busy.ShouldBeTrue();
        page.Cover.Status.ShouldBe(text["produced.cover.working"], "the panel says the cover is being made");
        page.Working.ShouldBeTrue("the page works while the cover is made");
        page.Cover.CancelCommand.Execute(null);
        await remake.WaitAsync(TimeSpan.FromSeconds(30));

        page.Cover.Busy.ShouldBeFalse();
        page.Working.ShouldBeFalse();
        page.Cover.Status.ShouldStartWith(text["produced.cover.canceled"]);
        page.Cover.Status.ShouldContain(text.Format("cost.exact", string.Empty).Trim(), Case.Sensitive, "the cover's words were paid: said with the cancel");
        (await File.ReadAllBytesAsync(cover)).ShouldBe(oldCover, "the old cover stays");
        Directory.GetFiles(folder, "*", SearchOption.AllDirectories).Select(Path.GetFileName).Order(StringComparer.Ordinal).ToList()
            .ShouldBe(filesBefore, "no intermediate file is left");
        var stored = (await h.Get<IVideoStore>().GetAsync(record.Id, None)).ShouldNotBeNull();
        (stored.CoverState, stored.CoverPath).ShouldBe((CoverState.Made, record.CoverPath), "the record keeps the old cover");
        page.Cover.HasCover.ShouldBeTrue();
    }

    private static T Named<T>(Avalonia.Visual root, string name)
        where T : Avalonia.Controls.Control =>
        Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants((Avalonia.LogicalTree.ILogical)root).OfType<T>().First(c => c.Name == name);

    /// <summary>An image server that paints a real picture for every request (scenes and cover) and keeps the requests.</summary>
    private sealed class PictureImages : IImageEngine
    {
        public List<ImageRequest> Requests { get; } = [];

        /// <summary>Awaited before a picture is painted (a slow local model in the cancel test).</summary>
        public Func<CancellationToken, Task> Before { get; set; } = _ => Task.CompletedTask;

        public string Code => "fal";

        public ImageEngineProblem? Problem(ResolvedModel model) => null;

        public async Task<ImageResult> GenerateAsync(ImageRequest request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            await Before(cancellationToken).ConfigureAwait(false);
            Directory.CreateDirectory(Path.GetDirectoryName(request.Output)!);
            File.Copy(TextLayerTests.Picture(TestFolders.New("pictures-"), 96, 160), request.Output, overwrite: true);
            return new ImageResult(request.Output, 0.03m);
        }
    }

    /// <summary>Keeps the activity panel's lines.</summary>
    private sealed class Lines : TMConcept.Core.Activity.IActivityLog
    {
        public List<(TMConcept.Core.Activity.ActivityLevel Level, string Text)> Items { get; } = [];

        public void Add(TMConcept.Core.Activity.ActivityLevel level, string text) => Items.Add((level, text));

        public void Add(TMConcept.Core.Activity.ActivityLevel level, string text, string fileText) => Items.Add((level, text));
    }

    /// <summary>Settings whose save always fails (a full or read-only disk).</summary>
    private sealed class UnsavedSettings : ISettingsAccess
    {
        public TMConcept.Core.Settings.AppSettings Settings { get; } = new();

        public event EventHandler? Changed
        {
            add { }
            remove { }
        }

        public Task SaveAsync(TMConcept.Core.Settings.AppSettings settings, CancellationToken cancellationToken) =>
            Task.FromException(new IOException("The disk is full."));
    }

    /// <summary>Reports as they come (no thread hop).</summary>
    private sealed class SyncProgress(Action<VideoProgress> report) : IProgress<VideoProgress>
    {
        public void Report(VideoProgress value) => report(value);
    }

    /// <summary>Keeps the error lines of every logger.</summary>
    private sealed class Logs : ILoggerProvider
    {
        private readonly List<string> _errors = [];

        public IReadOnlyList<string> Errors
        {
            get
            {
                lock (_errors)
                {
                    return [.. _errors];
                }
            }
        }

        public ILogger CreateLogger(string categoryName) => new Logger(this);

        public void Dispose()
        {
        }

        private sealed class Logger(Logs owner) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Error;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                if (logLevel >= LogLevel.Error)
                {
                    lock (owner._errors)
                    {
                        owner._errors.Add(formatter(state, exception));
                    }
                }
            }
        }
    }
}
