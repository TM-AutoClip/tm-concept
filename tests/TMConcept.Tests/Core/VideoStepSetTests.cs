using Shouldly;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Styles;

namespace TMConcept.Tests.Core;

/// <summary>
/// S3 (28 Nov 2026, B9 of the code layout report): which model steps a video uses is written once — the checklist, the "make ready" before
/// videos start and the version editor read the same lists.
/// </summary>
public sealed class VideoStepSetTests
{
    private readonly CoverBox _cover = new();

    private readonly VideoStepSet _steps;

    public VideoStepSetTests() => _steps = new(new TMConcept.Core.Videos.QualityRules(), _cover);

    [Fact]
    public void TheCodeIsAlwaysMadeReadyTheOthersOnlyWhenChosenAndTheQualityCheckOnlyWhenTheTemplateReviews()
    {
        var careful = new ProductionSettings { Quality = QualityMode.Careful };
        var fast = new ProductionSettings { Quality = QualityMode.Fast };

        _steps.Required(_ => false, careful).ShouldBe([PipelineSteps.VideoCode], "the code model is required even when nothing is chosen");
        _steps.Required(_ => true, careful).ShouldBe([PipelineSteps.VideoCode, PipelineSteps.Images, PipelineSteps.ImagePoints, PipelineSteps.Speech,
            PipelineSteps.QualityCheck]);
        _steps.Required(_ => true, fast).ShouldNotContain(PipelineSteps.QualityCheck, "a Fast template never loads the reviewer (F11)");
        _steps.Required(s => s == PipelineSteps.Speech, careful).ShouldBe([PipelineSteps.VideoCode, PipelineSteps.Speech]);
    }

    [Fact]
    public void TheCoverModelsAreMadeReadyOnlyWithTheBoxOnAndBothChosen()
    {
        var fast = new ProductionSettings { Quality = QualityMode.Fast };
        _steps.Required(_ => true, fast).ShouldNotContain(PipelineSteps.CoverText, "\"Kapak da üret\" is off");

        _cover.On = true;
        _steps.Required(_ => true, fast).ShouldBe([PipelineSteps.VideoCode, PipelineSteps.Images, PipelineSteps.ImagePoints, PipelineSteps.Speech,
            PipelineSteps.CoverText, PipelineSteps.CoverImage]);
        _steps.Required(s => s != PipelineSteps.CoverImage, fast).ShouldNotContain(PipelineSteps.CoverText, "one cover model without the other makes no cover");
        _steps.Page.ShouldContain(PipelineSteps.CoverText);
        _steps.Page.ShouldContain(PipelineSteps.CoverImage);
    }

    /// <summary>"Kapak da üret" as a test sets it.</summary>
    private sealed class CoverBox : TMConcept.Core.Covers.ICoverSwitch
    {
        public bool On { get; set; }
    }

    [Fact]
    public void EveryStepARunUsesIsAPickerRowOfTheVideoPage()
    {
        _steps.Run.ShouldAllBe(s => _steps.Page.Contains(s));
        _steps.Page.ShouldContain(PipelineSteps.Concepts, "the AI edit of an approved concept uses it on the video page");
        _steps.Run.ShouldNotContain(PipelineSteps.Concepts);
        _steps.Version.ShouldBe([PipelineSteps.VideoCode, PipelineSteps.Speech]);
        _steps.RequiredForVersion(PipelineSteps.Speech, chosen: false).ShouldBeEmpty("a silent version needs no voice");
        _steps.RequiredForVersion(PipelineSteps.VideoCode, chosen: true).ShouldBe([PipelineSteps.VideoCode]);
    }
}
