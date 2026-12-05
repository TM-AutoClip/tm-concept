using Avalonia.Headless.XUnit;
using Shouldly;
using TMConcept.Core.Costs;
using TMConcept.Core.Models;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Profiles;
using TMConcept.Core.Videos;
using TMConcept.Desktop.Videos;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// The video run made of steps from DI (S5 of the code layout report, B19): the first make's steps, their rows and weights as the static
/// list had them, one screen descriptor per step, and the estimate's lines in their order.
/// </summary>
public sealed class VideoStepsTests
{
    private static StepModelChoice Chosen(string step) => new() { Step = step, Provider = "openai", Model = "m" };

    [AvaloniaFact]
    public void TheStepsRunInTheOrderOfTheWorkWithTheWeightsTheyAlwaysHad()
    {
        using var h = new DesktopHarness();
        var steps = h.Get<IEnumerable<IVideoStep>>().OrderBy(s => s.Order).ToList();
        steps.Select(s => s.Order).ShouldBeUnique();
        var all = new VideoStepChoices(Chosen(PipelineSteps.Speech), Chosen(PipelineSteps.Images), Chosen(PipelineSteps.QualityCheck));

        steps.SelectMany(s => s.Rows(all)).ShouldBe([(VideoStepKind.Prepare, 2.0), (VideoStepKind.Speech, 20.0), (VideoStepKind.Images, 15.0),
            (VideoStepKind.Timing, 1.0), (VideoStepKind.Code, 15.0), (VideoStepKind.Render, 40.0), (VideoStepKind.Quality, 6.0), (VideoStepKind.Mux, 5.0),
            (VideoStepKind.Save, 2.0)]);
        steps.SelectMany(s => s.Rows(new VideoStepChoices(null, null, null))).Select(r => r.Step)
            .ShouldBe([VideoStepKind.Prepare, VideoStepKind.Timing, VideoStepKind.Code, VideoStepKind.Render, VideoStepKind.Mux, VideoStepKind.Save],
                "a step the run does not do has no row");

        // Plan 0.1.93: the cover after the saved video, only with both cover models chosen.
        var cover = all with { CoverText = Chosen(PipelineSteps.CoverText), CoverImage = Chosen(PipelineSteps.CoverImage) };
        steps.SelectMany(s => s.Rows(cover)).Last().ShouldBe((VideoStepKind.Cover, 4.0));
        steps.SelectMany(s => s.Rows(all with { CoverText = Chosen(PipelineSteps.CoverText) })).ShouldNotContain(r => r.Step == VideoStepKind.Cover,
            "a cover needs its picture model too");
    }

    [AvaloniaFact]
    public void EveryStepHasOneDescriptorAndTheRowsFollowTheWork()
    {
        using var h = new DesktopHarness();
        var views = h.Get<IEnumerable<IVideoStepView>>().ToList();
        views.Select(v => v.Step).OrderBy(s => s).ToList().ShouldBe([.. Enum.GetValues<VideoStepKind>()], "one descriptor per step, none twice");
        views.Where(v => v.ShowsCall).Select(v => v.Step).ShouldBe([VideoStepKind.Code]);
        views.Where(v => v.ClearsDetail).Select(v => v.Step).ShouldBe([VideoStepKind.Render]);

        var progress = h.Get<Func<ProductionProgressViewModel>>()();
        progress.Begin("work.video", string.Empty);
        progress.Stages.Select(s => s.Step).ShouldBe(Enum.GetValues<VideoStepKind>());
        progress.Stages.ShouldAllBe(s => s.Title.Length > 0 && s.Title != s.View.TitleKey, "every title has its text");
    }

    [AvaloniaFact]
    public void TheEstimateAddsItsLinesInOneOrder()
    {
        using var h = new DesktopHarness();
        var lines = h.Get<IEnumerable<IVideoCostLine>>().OrderBy(l => l.Order).ToList();
        lines.Select(l => l.Order).ShouldBeUnique();
        lines.Select(l => l.GetType()).ShouldBe([typeof(CodeCallCostLine), typeof(PlanPartsCostLine), typeof(PlanNotesCostLine), typeof(ImagePromptsCostLine), typeof(SceneImagesCostLine),
            typeof(NarrationCostLine), typeof(MusicCostLine), typeof(CoverCostLine)]);
        h.Get<IVideoCostEstimator>().Estimate([], new Profile { Name = "p" }, null, null, null, null, true).ShouldBe(CostEstimate.Zero);
    }
}
