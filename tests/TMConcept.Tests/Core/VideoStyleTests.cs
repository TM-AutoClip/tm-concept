using System.Text.Json;
using Shouldly;
using TMConcept.Core.Profiles;
using TMConcept.Core.Render;
using TMConcept.Core.Styles;
using TMConcept.Core.Videos;

namespace TMConcept.Tests.Core;

/// <summary>
/// Templates (0.1.19): the shared tables (palettes, fonts, closing sentences), what a template resolves to, what can be saved, and the
/// frozen settings a video takes when it starts (S1; videos made before templates keep their old behaviour).
/// </summary>
public sealed class VideoStyleTests
{
    [Fact]
    public void TheDefaultPaletteIsTheLookBeforeTemplatesAndEveryPaletteIsComplete()
    {
        var old = new RenderTheme();
        var palette = Styled.Resolver.Palette(null);
        palette.Id.ShouldBe(VideoPalettes.DefaultId);
        VideoStyleRules.Theme(palette).ShouldBeEquivalentTo(old);
        VideoPalettes.All.Select(p => p.Id).ShouldBeUnique();
        foreach (var each in VideoPalettes.All)
        {
            foreach (var token in PaletteTokens.All)
            {
                PaletteColors.Value(each, token).ShouldMatch("^#[0-9A-F]{6}$");
            }
        }
    }

    [Fact]
    public void FontsAreOflWithAStaticFileAndRussianFallsBackToACyrillicFont()
    {
        VideoFonts.All.Select(f => f.Id).ShouldBeUnique();
        VideoFonts.All.Count.ShouldBeInRange(4, 8);
        VideoFonts.All.ShouldAllBe(f => f.Licence == "OFL-1.1" && f.RegularFile.EndsWith(".ttf") && !f.RegularFile.Contains('['));
        Styled.Typography.FindFont(VideoFonts.CyrillicFallbackId)!.Cyrillic.ShouldBeTrue();

        var poppins = new VideoStyle { Identity = { FontId = "poppins" } };
        Styled.Resolver.Font(poppins.Identity, ContentLanguages.Turkish).Id.ShouldBe("poppins");
        Styled.Resolver.Font(poppins.Identity, ContentLanguages.Russian).Id.ShouldBe(VideoFonts.CyrillicFallbackId);
        Styled.Resolver.Font(new VideoStyle { Identity = { FontId = "gone" } }.Identity, ContentLanguages.English).Id.ShouldBe(VideoFonts.DefaultId);
        Styled.Resolver.Palette(new VideoStyle { Identity = { PaletteId = "gone" } }.Identity).Id.ShouldBe(VideoPalettes.DefaultId);
    }

    [Fact]
    public void EveryOutputLanguageHasEveryClosingSentenceInBothWordings()
    {
        foreach (var language in ContentLanguages.All)
        {
            var table = VideoStyleRules.ClosingFor(language).ShouldNotBeNull(language);
            table.SubscribeLabel.ShouldNotBeNullOrWhiteSpace();
            table.FollowLabel.ShouldNotBeNullOrWhiteSpace();
            table.Lines.Select(l => l.Phrase).ShouldBe(Enum.GetValues<ClosingPhrase>(), ignoreOrder: true);
            table.Lines.ShouldAllBe(l => l.Subscribe.Trim().Length > 0 && l.Follow.Trim().Length > 0);
        }

        ClosingPhrases.All.Select(l => l.Code).ShouldBeUnique();
    }

    [Fact]
    public void TheClosingFollowsThePlatformWordingAndThePlacement()
    {
        var style = new VideoStyle { Identity = { Closing = ClosingPlacement.Voice, ClosingPhrase = ClosingPhrase.WhatsNext, ClosingPlatform = ClosingPlatform.YouTube } };
        var youtube = Styled.Resolver.Closing(style.Identity, ContentLanguages.Turkish).ShouldNotBeNull();
        youtube.ShouldBe(new ClosingText("Devamı için abone olmayı unutma!", "Abone ol", Voice: true, Screen: false));

        style.Identity.ClosingPlatform = ClosingPlatform.Instagram;
        style.Identity.ClosingPhrase = ClosingPhrase.MoreVideos;
        style.Identity.Closing = ClosingPlacement.Both;
        Styled.Resolver.Closing(style.Identity, ContentLanguages.Turkish)
            .ShouldBe(new ClosingText("Diğer videolar için takip etmeyi unutma!", "Takip et", Voice: true, Screen: true));

        style.Identity.ClosingPlatform = ClosingPlatform.TikTok;
        style.Identity.Closing = ClosingPlacement.Screen;
        style.Identity.ClosingPhrase = ClosingPhrase.Short;
        Styled.Resolver.Closing(style.Identity, ContentLanguages.English).ShouldBe(new ClosingText("Don't forget to follow!", "Follow", Voice: false, Screen: true));
    }

    [Fact]
    public void NoClosingWhenOffOrWithoutATemplateAndAMissingLanguageIsToldApart()
    {
        Styled.Resolver.Closing(null, ContentLanguages.Turkish).ShouldBeNull();
        Styled.Resolver.Closing(new VideoStyle().Identity, ContentLanguages.Turkish).ShouldBeNull();
        Styled.Resolver.ClosingMissing(new VideoStyle().Identity, "ja").ShouldBeFalse();

        var on = new VideoStyle { Identity = { Closing = ClosingPlacement.Both } };
        Styled.Resolver.Closing(on.Identity, "ja").ShouldBeNull();
        Styled.Resolver.ClosingMissing(on.Identity, "ja").ShouldBeTrue();
        Styled.Resolver.ClosingMissing(on.Identity, ContentLanguages.English).ShouldBeFalse();
    }

    [Fact]
    public void ANewTemplateHasTheDecidedDefaults()
    {
        var style = new VideoStyle();
        style.Identity.ProgressBar.ShouldBeFalse();
        style.Identity.Subtitles.ShouldBeTrue();
        style.Identity.Closing.ShouldBe(ClosingPlacement.Off);
        style.Identity.PaletteId.ShouldBe(VideoPalettes.DefaultId);
        style.Identity.FontId.ShouldBe(VideoFonts.DefaultId);
        VideoStyleLimits.Max.ShouldBe(20);
    }

    [Fact]
    public void ProblemsNameEverythingThatCannotBeSaved()
    {
        Styled.TemplateChecks.Problems(new VideoStyle { Name = "Tarih" }).ShouldBeEmpty();
        Styled.TemplateChecks.Problems(new VideoStyle { Name = "  " }).ShouldBe([VideoStyleProblem.NameMissing]);
        Styled.TemplateChecks.Problems(new VideoStyle { Name = new string('a', VideoStyleLimits.NameMax + 1) }).ShouldBe([VideoStyleProblem.NameTooLong]);
        Styled.TemplateChecks.Problems(new VideoStyle { Name = "x", Identity = { PaletteId = "gone", FontId = "gone", TitlePosition = (TitlePosition)9 } })
            .ShouldBe([VideoStyleProblem.UnknownPalette, VideoStyleProblem.UnknownFont, VideoStyleProblem.UnknownValue]);
    }

    [Fact]
    public void FrozenSettingsAreACopyAndSetTheOldSubtitlesField()
    {
        var style = new VideoStyle { Name = "Tarih", Identity = { Subtitles = false, ProgressBar = true, PaletteId = "paper", Closing = ClosingPlacement.Both } };
        var builder = new VideoSettingsBuilder();
        builder.UseTemplate(style, VideoSettingsProblem.NoTemplate);
        var settings = builder.Build().Settings.ShouldNotBeNull();
        var options = new VideoOptions { Settings = settings, Subtitles = settings.Subtitles };
        style.Name = "Changed after start";
        style.Identity.Subtitles = true;

        settings.Template.Name.ShouldBe("Tarih");
        settings.Template.ShouldNotBeSameAs(style);
        options.Subtitles.ShouldBeFalse();
        Styled.Resolver.SubtitlesOn(options).ShouldBeFalse();
        Styled.Resolver.ProgressBarOn(options).ShouldBeTrue();
    }

    [Fact]
    public void AVideoWithoutSettingsBehavesAsBefore()
    {
        var old = JsonSerializer.Deserialize("""{"engine":0,"codeProvider":"p","codeModel":"m","images":"none","speech":true,"subtitles":false}""",
            CoreJsonContext.Default.VideoOptions).ShouldNotBeNull();
        old.Settings.ShouldBeNull();
        Styled.Resolver.SubtitlesOn(old).ShouldBeFalse();
        Styled.Resolver.ProgressBarOn(old).ShouldBeFalse();
        Styled.Resolver.SubtitlesOn(new VideoOptions()).ShouldBeTrue();

        // S1: the settings of 0.1.62 and before were stored in another shape ("style") and are not read.
        var before = JsonSerializer.Deserialize("""{"subtitles":true,"style":{"subtitles":false,"drawStyle":3}}""", CoreJsonContext.Default.VideoOptions)
            .ShouldNotBeNull();
        before.Settings.ShouldBeNull();
    }

    [Fact]
    public void TheSettingsSurviveTheStoredJson()
    {
        var options = new VideoOptions
        {
            Settings = Styled.Of(new VideoStyle
            {
                Name = "Neon",
                Identity = { FontId = "anton", TitleStyle = TitleStyle.Boxed, TitlePosition = TitlePosition.BottomRight, Closing = ClosingPlacement.Screen, ClosingPhrase = ClosingPhrase.Thanks, ClosingPlatform = ClosingPlatform.TikTok },
            }, DrawStyle.Neon, MotionIntensity.Lively).WithRun(new RunLook { Words = "neon ink" }),
        };

        var json = JsonSerializer.Serialize(options, CoreJsonContext.Default.VideoOptions);
        var back = JsonSerializer.Deserialize(json, CoreJsonContext.Default.VideoOptions).ShouldNotBeNull();
        JsonSerializer.Serialize(back, CoreJsonContext.Default.VideoOptions).ShouldBe(json);
        using (var document = JsonDocument.Parse(json))
        {
            document.RootElement.GetProperty("settings").EnumerateObject().Select(p => p.Name).ShouldBe(["template", "look", "media", "run"],
                "the flat members are views of the parts, not stored twice");
        }

        back.Settings.ShouldNotBeNull().TitlePosition.ShouldBe(TitlePosition.BottomRight);
        (back.Settings.DrawStyle, back.Settings.Motion, back.Settings.ChosenStyle).ShouldBe((DrawStyle.Neon, MotionIntensity.Lively, "neon ink"),
            "the chosen look and the run's own style are kept with the video");
    }

    [Fact]
    public void TheModelsChoiceIsTheRunsOwnAndNeverChangesTheProfilesLook()
    {
        var settings = Styled.Of(new VideoStyle { Name = "T" });
        var chosen = settings.WithRun(new RunLook { Preset = DrawStyle.StickFigure });

        chosen.DrawStyle.ShouldBe(DrawStyle.StickFigure);
        chosen.Look.DrawStyle.ShouldBe(DrawStyle.Auto, "the profile's choice stays the AI's");
        settings.DrawStyle.ShouldBe(DrawStyle.Auto, "the frozen settings are not changed");
        settings.WithRun(new RunLook { Words = "chalk on slate" }).ChosenStyle.ShouldBe("chalk on slate");
    }

    [Fact]
    public void AReferenceSetsTheTempoItSuggestsWithoutChangingTheTemplate()
    {
        var reference = new TMConcept.Core.References.ReferenceTempoProfile { CutsPer10Seconds = 9 };
        var template = new VideoStyle { Name = "T", Production = { Tempo = TMConcept.Core.Speech.NarrationTempo.Relaxed } };
        var settings = Styled.Of(template, reference: reference);

        Styled.Tempos.Of(settings).Kind.ShouldBe(Styled.References.Suggest(reference).Tempo);
        settings.Template.Production.Tempo.ShouldBe(TMConcept.Core.Speech.NarrationTempo.Relaxed);
        Styled.Tempos.Of(Styled.Of(template)).Kind.ShouldBe(TMConcept.Core.Speech.NarrationTempo.Relaxed, "without a reference the template's tempo");
    }

    [Fact]
    public void TitlePositionsAreTheNineCellsOfTheGrid()
    {
        foreach (var position in Enum.GetValues<TitlePosition>())
        {
            var anchor = TitleAnchors.Of(position);
            TitleAnchors.At(anchor.Row, anchor.Column).ShouldBe(position);
        }

        Enum.GetValues<TitlePosition>().Length.ShouldBe(9);
        TitleAnchors.Of(TitlePosition.TopLeft).ShouldBe(new TitleAnchor(0, 0, 0, 0));
        TitleAnchors.Of(TitlePosition.MiddleCenter).ShouldBe(new TitleAnchor(0.5, 0.5, 1, 1));
        TitleAnchors.Of(TitlePosition.BottomRight).ShouldBe(new TitleAnchor(1, 1, 2, 2));
        Should.Throw<ArgumentOutOfRangeException>(() => TitleAnchors.Of((TitlePosition)9));
        Should.Throw<ArgumentOutOfRangeException>(() => TitleAnchors.At(3, 0));
    }
}
