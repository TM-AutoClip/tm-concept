using Shouldly;
using TMConcept.Core.Chat;
using TMConcept.Core.Videos;

namespace TMConcept.Tests.Core;

/// <summary>The progress of a video run: its plan, the money it paid so far, the code call's line and a share that never goes back.</summary>
public sealed class VideoStepProgressTests
{
    private static (VideoStepProgress Steps, List<VideoProgress> Reports) Make(params (VideoStepKind Step, double Weight)[] steps)
    {
        var reports = new List<VideoProgress>();
        return (new VideoStepProgress(steps, new ForwardProgress<VideoProgress>(reports.Add)), reports);
    }

    [Fact]
    public void ThePlanIsTheStepsInOrderAndFinishingOneRunsTheNext()
    {
        var (steps, reports) = Make((VideoStepKind.Prepare, 2), (VideoStepKind.Code, 15), (VideoStepKind.Render, 40));

        steps.Plan.ShouldBe([VideoStepKind.Prepare, VideoStepKind.Code, VideoStepKind.Render]);
        steps.Report(VideoStepKind.Prepare, 0);
        steps.Finish(VideoStepKind.Prepare);
        reports[^1].Step.ShouldBe(VideoStepKind.Code, "the steps follow each other");
        reports[^1].Plan.ShouldBe(steps.Plan);
        steps.Finish(VideoStepKind.Code);
        steps.Finish(VideoStepKind.Render);
        reports[^1].Step.ShouldBeNull("nothing runs after the last step");
        reports[^1].Share.ShouldBe(1);
    }

    [Fact]
    public void SpendingAddsUpAndIsReportedAtOnce()
    {
        var (steps, reports) = Make((VideoStepKind.Speech, 1), (VideoStepKind.Images, 1));
        var id = Guid.NewGuid();
        steps.Report(VideoStepKind.Speech, 0.5, done: 1, total: 2);

        steps.Spend(new VideoCost { VideoId = id, Step = "speech", Usd = 0.012m });
        steps.Spend(new VideoCost { VideoId = id, Step = "images", Usd = 0.03m });

        steps.SpentUsd.ShouldBe(0.042m);
        steps.Spent.Count.ShouldBe(2);
        reports[^1].SpentUsd.ShouldBe(0.042m);
        (reports[^1].Step, reports[^1].Done, reports[^1].Total).ShouldBe((VideoStepKind.Speech, 1, 2), "a spend keeps the step and its scenes");
    }

    [Fact]
    public void TheCodeCallPassesThroughUntilAnotherStepRuns()
    {
        var (steps, reports) = Make((VideoStepKind.Code, 1), (VideoStepKind.Render, 1));
        var call = new ChatProgress(ChatPhase.Writing, TimeSpan.FromSeconds(4), 1200, "x");
        steps.Report(VideoStepKind.Code, 0.1);

        steps.Call(call);

        reports[^1].Call.ShouldBe(call);
        reports[^1].Step.ShouldBe(VideoStepKind.Code);
        steps.Finish(VideoStepKind.Code);
        reports[^1].Call.ShouldBeNull();
        steps.Report(VideoStepKind.Render, 0.5, "frame 40/80");
        (reports[^1].Detail, reports[^1].Call).ShouldBe(("frame 40/80", (ChatProgress?)null));
    }

    [Fact]
    public void TheShareNeverGoesBack()
    {
        var (steps, reports) = Make((VideoStepKind.Prepare, 2), (VideoStepKind.Speech, 20), (VideoStepKind.Timing, 1), (VideoStepKind.Render, 40));
        steps.Report(VideoStepKind.Prepare, 0);
        steps.Finish(VideoStepKind.Prepare);
        for (var i = 1; i <= 4; i++)
        {
            steps.Report(VideoStepKind.Speech, i / 4.0, done: i, total: 4);
            steps.Spend(new VideoCost { Step = "speech", Usd = 0.001m });
        }

        steps.Finish(VideoStepKind.Speech);
        steps.Report(VideoStepKind.Timing, 0);
        steps.Finish(VideoStepKind.Timing);
        steps.Report(VideoStepKind.Render, 0.3);
        steps.Report(VideoStepKind.Render, 0.9);
        steps.Finish(VideoStepKind.Render);

        reports.Select(r => r.Share).ShouldBeInOrder();
        reports.Select(r => r.SpentUsd).ShouldBeInOrder();
        reports[^1].Share.ShouldBe(1);
    }

    [Fact]
    public void TheMusicModelsProgressPassesThroughUntilAnotherStepRuns()
    {
        var (steps, reports) = Make((VideoStepKind.Timing, 1), (VideoStepKind.Code, 1));
        steps.Report(VideoStepKind.Timing, 0);

        steps.MusicReporter.Report(new TMConcept.Core.Music.MusicProgress(2, 3, 16, 40, TMConcept.Core.Music.MusicProgressUnit.Blocks));

        reports[^1].Step.ShouldBe(VideoStepKind.Timing);
        reports[^1].Music.ShouldNotBeNull().Percent.ShouldBe(40);
        steps.Spend(new VideoCost { VideoId = Guid.NewGuid(), Step = "music", Usd = 0.1m });
        reports[^1].Music.ShouldNotBeNull("a spend keeps the music line");
        steps.Finish(VideoStepKind.Timing);
        reports[^1].Music.ShouldBeNull("the next step starts without it");
    }
}
