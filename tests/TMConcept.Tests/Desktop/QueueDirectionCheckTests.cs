using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Shouldly;
using TMConcept.Core.Concepts;
using TMConcept.Core.Models;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Profiles;
using TMConcept.Core.Styles;
using TMConcept.Core.Videos;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Startup;
using TMConcept.Desktop.ViewModels;
using TMConcept.Desktop.Videos;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// Group audit "yön" (5 Dec 2026): the queue keeps the videos of both directions and makes each with its own direction's template and
/// models, but the page's checklist looks only at the direction shown on top. A queue holding videos of the other direction whose template
/// or code model is not chosen there is refused at the press, naming that direction (before, it started and every such video failed before
/// its start, one by one, with the page's checklist all green). The Produced page says why its list is empty when every video is of the
/// other direction.
/// </summary>
public sealed class QueueDirectionCheckTests
{
    private static readonly CancellationToken None = CancellationToken.None;

    private sealed record Scene(DesktopHarness H, Profile Profile, Concept Wide) : IDisposable
    {
        public void Dispose() => H.Dispose();
    }

    // A vertical profile with a template and a code model chosen in the vertical direction only, and a queued horizontal concept.
    private static async Task<Scene> StartAsync()
    {
        var h = new DesktopHarness();
        await FirstRunTests.CreateAsync(h);
        var profile = new Profile { Name = "Byzantium", ContentLanguage = ContentLanguages.English, ConceptText = "x", Format = VideoFormat.Vertical };
        await h.Get<IProfileStore>().SaveAsync(profile, None);
        var style = new VideoStyle { Name = "Plain" };
        await h.Get<IVideoStyleStore>().SaveAsync(style, None);
        var tall = new ChoiceScope(profile.Id, VideoFormat.Vertical);
        await h.Get<IProfileChoiceStore<TemplateChoice>>().SaveAsync(tall, new TemplateChoice { TemplateId = style.Id }, None);
        await h.Get<IStepModelStore>().SaveAsync(new StepModelChoice
        {
            ProfileId = profile.Id, Format = VideoFormat.Vertical, Step = PipelineSteps.VideoCode, Provider = "anthropic", Model = "claude-sonnet-5-5",
        }, None);
        var wide = new Concept
        {
            ProfileId = profile.Id, Title = "The fleet", Summary = "s", Content = "c", Language = ContentLanguages.English,
            Format = VideoFormat.Horizontal, TargetSeconds = 480, Status = ConceptStatus.Queued,
        };
        await h.Get<IConceptStore>().AddAsync([wide], None);
        await h.Get<IQueueStore>().AddAsync(new QueueItem { ProfileId = profile.Id, ConceptId = wide.Id }, None);
        return new Scene(h, profile, wide);
    }

    [AvaloniaFact]
    public async Task AQueuedDirectionWithoutItsTemplateAndCodeModelIsNamedAndTheChoicesOfTheShownOneDoNotCount()
    {
        using var s = await StartAsync();
        var check = s.H.Get<IQueueDirectionCheck>();
        var text = s.H.Get<IAppText>();
        var items = await s.H.Get<IQueueStore>().ListAsync(s.Profile.Id, None);
        var wide = new ChoiceScope(s.Profile.Id, VideoFormat.Horizontal);
        var direction = text["shape.switch.horizontal"];

        (await check.MissingAsync(s.Profile.Id, items, None))
            .ShouldBe(text.Format("video.queue.direction_missing", direction, text["video.style.both"]), "the vertical choices are not the horizontal video's");

        await s.H.Get<IStepModelStore>().SaveAsync(new StepModelChoice
        {
            ProfileId = s.Profile.Id, Format = VideoFormat.Horizontal, Step = PipelineSteps.VideoCode, Provider = "anthropic", Model = "claude-opus-5-5",
        }, None);
        (await check.MissingAsync(s.Profile.Id, items, None)).ShouldBe(text.Format("video.queue.direction_missing", direction, text["video.style.none"]));

        var style = (await s.H.Get<IVideoStyleStore>().ListAsync(None)).Single();
        await s.H.Get<IProfileChoiceStore<TemplateChoice>>().SaveAsync(wide, new TemplateChoice { TemplateId = style.Id }, None);
        (await check.MissingAsync(s.Profile.Id, items, None)).ShouldBeNull("the horizontal direction has its own template and code model now");

        // A direction shown on top is the page's checklist's (its unsaved choices included), not this check's.
        await s.H.Get<IStepModelStore>().ClearAsync(PipelineSteps.VideoCode, wide, None);
        await s.H.Get<IShapeSelection>().SelectAsync(s.Profile, VideoFormat.Horizontal, None);
        (await check.MissingAsync(s.Profile.Id, items, None)).ShouldBeNull();
        (await check.MissingAsync(s.Profile.Id, [], None)).ShouldBeNull("an empty queue");
    }

    [AvaloniaFact]
    public async Task WithTheCoverBoxOnAQueuedDirectionWithoutCoverModelsIsNamedAsAWarning()
    {
        // Plan 0.1.94: those videos would be made coverless without a word (the queue is not held up for an optional step).
        using var s = await StartAsync();
        var check = s.H.Get<IQueueDirectionCheck>();
        var text = s.H.Get<IAppText>();
        var items = await s.H.Get<IQueueStore>().ListAsync(s.Profile.Id, None);
        var store = s.H.Get<IStepModelStore>();
        var direction = text["shape.switch.horizontal"];

        (await check.CoverGapAsync(s.Profile.Id, items, None)).ShouldBeNull("the box is off: no cover is asked for");

        s.H.Get<IAppSession>().Settings.MakeCover = true;
        await store.SaveAsync(new StepModelChoice
        {
            ProfileId = s.Profile.Id, Format = VideoFormat.Vertical, Step = PipelineSteps.CoverText, Provider = "anthropic", Model = "claude-sonnet-5-5",
        }, None);
        (await check.CoverGapAsync(s.Profile.Id, items, None)).ShouldBe(text.Format("video.queue.direction_cover", direction,
            text["steps.short." + PipelineSteps.CoverText] + ", " + text["steps.short." + PipelineSteps.CoverImage]), "the vertical choices are not the horizontal video's");

        await store.SaveAsync(new StepModelChoice
        {
            ProfileId = s.Profile.Id, Format = VideoFormat.Horizontal, Step = PipelineSteps.CoverText, Provider = "anthropic", Model = "claude-sonnet-5-5",
        }, None);
        (await check.CoverGapAsync(s.Profile.Id, items, None)).ShouldBe(text.Format("video.queue.direction_cover", direction,
            text["steps.short." + PipelineSteps.CoverImage]));

        await store.SaveAsync(new StepModelChoice
        {
            ProfileId = s.Profile.Id, Format = VideoFormat.Horizontal, Step = PipelineSteps.CoverImage, Provider = "fal", Model = "fal-ai/flux-2/flash",
        }, None);
        (await check.CoverGapAsync(s.Profile.Id, items, None)).ShouldBeNull("the horizontal direction has both cover models");
        (await check.MissingAsync(s.Profile.Id, items, None)).ShouldNotBeNull("the cover models never stand in for the required choices");
    }

    [AvaloniaFact]
    public async Task TheQueueIsNotStartedAndTheReasonReachesThePageAndTheActivityPanel()
    {
        using var s = await StartAsync();
        await s.H.Get<IAppSession>().LoadAsync(None);
        await s.H.Get<IAppSession>().SelectProfileAsync(s.Profile, None);
        var page = s.H.Get<VideoViewModel>();
        await page.ActivateAsync();
        var text = s.H.Get<IAppText>();

        await page.ProduceAllCommand.ExecuteAsync(null);
        Dispatcher.UIThread.RunJobs();

        var expected = text.Format("video.queue.direction_missing", text["shape.switch.horizontal"], text["video.style.both"]);
        page.Status.ShouldBe(expected);
        s.H.Get<TMConcept.Desktop.Logging.ActivityLog>().Recent().ShouldContain(e => e.Text == expected);
        (await s.H.Get<IConceptStore>().GetAsync(s.Wide.Id, None)).ShouldNotBeNull().Status.ShouldBe(ConceptStatus.Queued, "nothing was started");
        (await s.H.Get<IQueueStore>().ListAsync(s.Profile.Id, None)).ShouldHaveSingleItem().LastErrorCode.ShouldBeEmpty("no item failed: the press was refused");
    }

    [AvaloniaFact]
    public async Task TheProducedListSaysWhyItIsEmpty()
    {
        using var s = await StartAsync();
        await s.H.Get<IAppSession>().LoadAsync(None);
        await s.H.Get<IAppSession>().SelectProfileAsync(s.Profile, None);
        var text = s.H.Get<IAppText>();
        var page = s.H.Get<ProducedViewModel>();
        await page.ActivateAsync();
        page.EmptyText.ShouldBe(text["video.produced.empty"], "no video yet");

        await s.H.Get<IVideoStore>().AddAsync(new VideoRecord
        {
            ConceptId = s.Wide.Id, ProfileId = s.Profile.Id, Title = "The fleet", Folder = "x", FileName = "video.mp4", Width = 1920, Height = 1080,
        }, [], None);
        await page.ActivateAsync();
        page.Items.ShouldBeEmpty("the vertical direction is shown");
        page.EmptyText.ShouldBe(text["produced.empty.direction"]);

        await page.Shape.SelectAsync(VideoFormat.Horizontal);
        for (var i = 0; i < 200 && page.Items.Count == 0; i++)
        {
            Dispatcher.UIThread.RunJobs();
            await Task.Delay(10);
        }

        page.Items.ShouldHaveSingleItem();
        page.EmptyText.ShouldBeEmpty();
        page.Search = "nothing like it";
        page.EmptyText.ShouldBe(text["produced.empty.search"]);
    }
}
