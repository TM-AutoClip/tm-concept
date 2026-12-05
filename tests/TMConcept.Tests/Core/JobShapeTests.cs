using Shouldly;
using TMConcept.Core.Concepts;
using TMConcept.Core.ContentKinds;
using TMConcept.Core.Profiles;
using TMConcept.Core.Videos;

namespace TMConcept.Tests.Core;

/// <summary>
/// Plan 0.1.89 (orientation prep): the job shape of this version is the profile's own direction and target length, so every reader that
/// moved onto <see cref="IJobShape"/> gets the same values as before: a vertical and a horizontal job keep their frame size and length. A
/// reader hands over the whole job it knows (<see cref="IJobShapeSource"/>, 0.1.89 review), so a job with a concept reads the same shape
/// until 0.1.90 moves it onto the concept.
/// </summary>
public sealed class JobShapeTests
{
    [Theory]
    [InlineData(VideoFormat.Vertical, 75)]
    [InlineData(VideoFormat.Horizontal, 600)]
    public void TheShapeIsTheProfilesDirectionAndLength(VideoFormat format, int seconds)
    {
        var profile = new Profile { Format = format, TargetSeconds = seconds };
        IJobShape shape = new ProfileJobShape();

        shape.FormatOf(new JobShapeSource(profile, null)).ShouldBe(format);
        shape.SecondsOf(new JobShapeSource(profile, null)).ShouldBe(seconds);
    }

    [Fact]
    public void AJobWithAConceptStillTakesTheProfilesShapeInThisVersion()
    {
        var profile = new Profile { Format = VideoFormat.Horizontal, TargetSeconds = 600 };
        IJobShapeSource job = new JobShapeSource(profile, new Concept { Title = "x" });
        IJobShape shape = new ProfileJobShape();

        job.Concept.ShouldNotBeNull();
        shape.FormatOf(job).ShouldBe(VideoFormat.Horizontal);
        shape.SecondsOf(job).ShouldBe(600);
    }

    [Fact]
    public void NoProfileIsAContractBreach()
    {
        IJobShape shape = new ProfileJobShape();
        Should.Throw<ArgumentNullException>(() => shape.FormatOf(null!));
        Should.Throw<ArgumentNullException>(() => shape.SecondsOf(null!));
        Should.Throw<ArgumentNullException>(() => shape.FormatOf(new JobShapeSource(null!, null)));
        Should.Throw<ArgumentNullException>(() => shape.SecondsOf(new JobShapeSource(null!, null)));
    }

    [Theory]
    [InlineData(VideoFormat.Vertical, 75, 1080, 1920)]
    [InlineData(VideoFormat.Horizontal, 600, 1920, 1080)]
    public void APromptsFrameAndLengthComeFromTheShapeAsBefore(VideoFormat format, int seconds, int width, int height)
    {
        var profile = new Profile { Format = format, TargetSeconds = seconds, ConceptText = "x" };

        var guide = Styled.Guidance.For(profile, null, PromptPart.Concept, "en");

        guide.Frame.Size().ShouldBe((width, height));
        guide.Length.Key.ShouldBe(Styled.Lengths.Of(seconds).Key);
    }
}
