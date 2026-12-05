using Shouldly;
using TMConcept.Core.Profiles;
using TMConcept.Core.Templates;

namespace TMConcept.Tests.Core;

public sealed class TemplateTests
{
    [Fact]
    public void FourTemplatesWithBothLanguages()
    {
        var all = new EmbeddedTemplateSource().All;
        all.Select(t => t.Id).ShouldBe(["history.byzantine", "history.ottoman", "technology.ancient", "technology.modern"]);
        foreach (var t in all)
        {
            t.Concept.Tr.ShouldNotBeNullOrWhiteSpace();
            t.Concept.En.ShouldNotBeNullOrWhiteSpace();
            t.ExtraPromptExamples.Tr.Count.ShouldBe(3);
            t.ExtraPromptExamples.En.Count.ShouldBe(3);
        }
    }

    [Fact]
    public void ATemplatesLengthsStayInsideTheirShapesLimits()
    {
        // Plan 0.1.90: each length is kept inside its own direction's limit (a tall video at most 180 s, a wide one 900 s).
        var template = new ChannelTemplate { TargetSecondsVertical = 600, TargetSecondsHorizontal = 5000 };
        var profile = new Profile();
        new TemplateApplier(Styled.Frames).Apply(template, profile);
        (profile.TargetSecondsVertical, profile.TargetSecondsHorizontal).ShouldBe((ProfileLimits.ShortSecondsMax, ProfileLimits.SecondsMax));
    }

    [Fact]
    public void ApplyingFillsTheProfileInItsLanguageAndNeverChangesTheTemplate()
    {
        var source = new EmbeddedTemplateSource();
        var template = source.Find("technology.modern")!;
        var profile = new Profile { ContentLanguage = ContentLanguages.Turkish, ConceptCounter = 3 };
        new TemplateApplier(Styled.Frames).Apply(template, profile);
        profile.Name.ShouldBe("İçinde Ne Var?");
        (profile.TargetSecondsVertical, profile.TargetSecondsHorizontal).ShouldBe((60, ProfileLimits.HorizontalSecondsStandard), "plan 0.1.90: both directions");
        profile.ConceptCounter.ShouldBe(3);

        profile.ConceptText = "changed by the user";
        template.Concept.Tr = "changed copy";
        source.Find("technology.modern")!.Concept.Tr.ShouldStartWith("Hayal:");
    }
}
