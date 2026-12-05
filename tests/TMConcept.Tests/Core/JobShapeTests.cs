using Shouldly;
using TMConcept.Core.Concepts;
using TMConcept.Core.ContentKinds;
using TMConcept.Core.Profiles;
using TMConcept.Core.Videos;

namespace TMConcept.Tests.Core;

/// <summary>
/// Plan 0.1.90: the direction is the job's. The job shape (<see cref="ConceptJobShape"/>, as DI registers it) takes a job's direction and
/// length from its concept; a job without a concept yet takes the profile's last chosen direction and the profile's own length of it; a new
/// version of a made video keeps its picture's direction. The profile carries one length per direction, read through the shapes.
/// </summary>
public sealed class JobShapeTests
{
    private static Profile Wide() => new() { Format = VideoFormat.Horizontal, TargetSecondsVertical = 90, TargetSecondsHorizontal = 600, ConceptText = "x" };

    [Theory]
    [InlineData(VideoFormat.Vertical, 90)]
    [InlineData(VideoFormat.Horizontal, 600)]
    public void WithoutAConceptTheShapeIsTheProfilesLastDirectionWithItsOwnLength(VideoFormat format, int seconds)
    {
        var profile = Wide();
        profile.Format = format;

        Styled.JobShape.FormatOf(new JobShapeSource(profile, null)).ShouldBe(format);
        Styled.JobShape.SecondsOf(new JobShapeSource(profile, null)).ShouldBe(seconds);
    }

    [Fact]
    public void AVerticalConceptInAHorizontalProfileIsVerticalWithItsOwnLength()
    {
        var job = new JobShapeSource(Wide(), new Concept { Title = "x", Format = VideoFormat.Vertical, TargetSeconds = 60 });

        Styled.JobShape.FormatOf(job).ShouldBe(VideoFormat.Vertical);
        Styled.JobShape.SecondsOf(job).ShouldBe(60);
        Styled.Frames.Of(Styled.JobShape.FormatOf(job)).Size().ShouldBe((1080, 1920), "its video is rendered tall");
    }

    [Fact]
    public void AConceptWithoutALengthTakesTheProfilesLengthOfItsDirection()
    {
        var job = new JobShapeSource(Wide(), new Concept { Title = "x", Format = VideoFormat.Vertical });

        Styled.JobShape.FormatOf(job).ShouldBe(VideoFormat.Vertical);
        Styled.JobShape.SecondsOf(job).ShouldBe(90, "the profile's vertical length, not its last chosen direction's");
    }

    [Fact]
    public void AMadeVersionKeepsItsPicturesDirection()
    {
        var profile = Wide();
        var made = new MadeVersionSource(profile, null, Styled.Frames.Of(1080, 1920).Format);

        made.Concept.ShouldBeNull();
        Styled.JobShape.FormatOf(made).ShouldBe(VideoFormat.Vertical);
        Styled.JobShape.SecondsOf(made).ShouldBe(90);
        new JobShapeSource(profile, null).MadeFormat.ShouldBeNull("a job not made yet has no made direction");
    }

    [Fact]
    public void EachShapeReadsAndWritesItsOwnProfileField()
    {
        var profile = new Profile();
        (profile.TargetSecondsVertical, profile.TargetSecondsHorizontal)
            .ShouldBe((ProfileLimits.VerticalSecondsStandard, ProfileLimits.HorizontalSecondsStandard), "a new profile has each direction's standard length");
        Styled.Frames.All.Select(s => s.SecondsStandard).ShouldBe([ProfileLimits.VerticalSecondsStandard, ProfileLimits.HorizontalSecondsStandard]);

        Styled.Frames.Of(VideoFormat.Horizontal).WriteSeconds(profile, 720);
        (profile.TargetSecondsVertical, profile.TargetSecondsHorizontal).ShouldBe((ProfileLimits.VerticalSecondsStandard, 720));
        Styled.Frames.Of(VideoFormat.Horizontal).SecondsOf(profile).ShouldBe(720);
        Styled.Frames.Of(VideoFormat.Vertical).SecondsOf(profile).ShouldBe(ProfileLimits.VerticalSecondsStandard);
    }

    [Fact]
    public void NoProfileIsAContractBreach()
    {
        Should.Throw<ArgumentNullException>(() => Styled.JobShape.FormatOf(null!));
        Should.Throw<ArgumentNullException>(() => Styled.JobShape.SecondsOf(null!));
        Should.Throw<ArgumentNullException>(() => Styled.JobShape.FormatOf(new JobShapeSource(null!, null)));
        Should.Throw<ArgumentNullException>(() => Styled.JobShape.SecondsOf(new JobShapeSource(null!, null)));
    }

    [Theory]
    [InlineData(VideoFormat.Vertical, 75, 1080, 1920)]
    [InlineData(VideoFormat.Horizontal, 600, 1920, 1080)]
    public void APromptsFrameAndLengthComeFromTheShape(VideoFormat format, int seconds, int width, int height)
    {
        var profile = new Profile { Format = format, ConceptText = "x" };
        Styled.Frames.Of(format).WriteSeconds(profile, seconds);

        var guide = Styled.Guidance.For(profile, null, null, PromptPart.Concept, "en");

        guide.Frame.Size().ShouldBe((width, height));
        guide.Length.Key.ShouldBe(Styled.Lengths.Of(seconds).Key);
        guide.Seconds.ShouldBe(seconds, "the guide carries the seconds read with its length and frame");
    }

    [Fact]
    public void AMadeVersionKeepsItsConceptsLengthWhenTheProfilesLengthChanged()
    {
        // Review of 0.1.90: a new version of a horizontal 480 s concept stays 480 s after the profile's horizontal length became 300.
        var profile = Wide();
        var concept = new Concept { Title = "x", Format = VideoFormat.Horizontal, TargetSeconds = 480 };
        profile.TargetSecondsHorizontal = 300;

        var made = new MadeVersionSource(profile, concept, Styled.Frames.Of(1920, 1080).Format);

        Styled.JobShape.FormatOf(made).ShouldBe(VideoFormat.Horizontal);
        Styled.JobShape.SecondsOf(made).ShouldBe(480, "the concept's own length, as its first version");
        Styled.JobShape.SecondsOf(new MadeVersionSource(profile, concept, VideoFormat.Vertical))
            .ShouldBe(90, "a picture in the other direction than the concept's takes the profile's length of that direction");
    }

    [Fact]
    public void AnAiEditKeepsTheEditedConceptsDirectionAndLength()
    {
        // Review of 0.1.90: a vertical 75 s concept of a profile now set to horizontal 480 s is edited as a vertical 75 s video; the prompt's
        // frame, length and seconds come from one guide.
        var profile = Wide();
        profile.TargetSecondsHorizontal = 480;
        var concept = new Concept { Title = "x", Format = VideoFormat.Vertical, TargetSeconds = 75 };

        var guide = Styled.Guidance.For(profile, concept, null, PromptPart.Concept, "en");
        var edit = new ConceptPromptBuilder().BuildEdit(new ConceptEditPromptInput(profile, "t", "s", "c", "shorter", guide));
        var fresh = Styled.Guidance.For(profile, null, null, PromptPart.Concept, "en");
        var written = new ConceptPromptBuilder().BuildEdit(new ConceptEditPromptInput(profile, "t", "s", "c", "shorter", fresh));

        (guide.Frame.Format, guide.Seconds, guide.Length.Key).ShouldBe((VideoFormat.Vertical, 75, Styled.Lengths.Of(75).Key));
        (edit.System + edit.User).ShouldContain("FORMAT: vertical short video; target length 75 s");
        (edit.System + edit.User).ShouldNotContain("480 s");
        (fresh.Frame.Format, fresh.Seconds).ShouldBe((VideoFormat.Horizontal, 480), "without a concept: the profile's last direction");
        (written.System + written.User).ShouldContain("FORMAT: horizontal video; target length 480 s");
    }
}
