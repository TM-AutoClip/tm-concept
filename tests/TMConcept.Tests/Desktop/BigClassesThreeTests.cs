using Avalonia.Headless.XUnit;
using Shouldly;
using TMConcept.Core.Concepts;
using TMConcept.Core.Markers;
using TMConcept.Core.Paths;
using TMConcept.Core.Scenes;
using TMConcept.Core.Speech;
using TMConcept.Core.Styles;
using TMConcept.Core.Videos;
using TMConcept.Desktop.Composition;
using TMConcept.Desktop.Os;
using TMConcept.Storage.Backup;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// Big classes 3 (0.1.88): the video assembler's version folder is a list of <see cref="IAssemblyStep"/>s in the container, the concept
/// generator, the backup service and the composition root hand their work to parts bound to interfaces, and the last former static classes
/// that decided or touched the disk are services (none is left <c>pending</c>).
/// </summary>
public sealed class BigClassesThreeTests
{
    [AvaloniaFact]
    public void TheVersionFolderStepsRunInTheOrderTheAssemblerWroteThem()
    {
        using var h = new DesktopHarness();
        h.Get<IEnumerable<IAssemblyStep>>().Select(s => s.GetType()).ShouldBe(
        [
            typeof(SubtitleFileStep), typeof(NarrationFileStep), typeof(SourcesStep), typeof(MusicKeepStep), typeof(InputFileStep),
            typeof(VideoFileStep), typeof(MotionCheckStep), typeof(SubtitleCheckStep), typeof(QualityKeepStep), typeof(ThumbnailStep),
        ]);
    }

    [AvaloniaFact]
    public void TheSplitServicesComeFromTheContainerAsOneInstanceEach()
    {
        using var h = new DesktopHarness();
        h.Get<IVersionSaver>().ShouldBeOfType<VersionSaver>();
        h.Get<IConceptRunPlanner>().ShouldBeOfType<ConceptRunPlanner>();
        h.Get<IConceptBatchCall>().ShouldBeOfType<ConceptBatchCall>();
        h.Get<IConceptDuplicateSift>().ShouldBeOfType<ConceptDuplicateSift>();
        h.Get<IConceptSceneRepair>().ShouldBeOfType<ConceptSceneRepair>();
        h.Get<IBackupCreator>().ShouldBeOfType<BackupCreator>();
        h.Get<IBackupRestorer>().ShouldBeOfType<BackupRestorer>();
        h.Get<IBackupVerifier>().ShouldBeOfType<BackupVerifier>();
        h.Get<IConceptPrompts>().ShouldBeSameAs(h.Get<IEditPrompts>(), "one prompt builder answers every prompt contract");
        h.Get<IWaveFile>().ShouldBeSameAs(h.Get<IWaveFile>());
        h.Get<IStyleTypography>().ShouldBeOfType<StyleTypography>();
    }

    [Fact]
    public void EveryOperatingSystemModuleIsListedAndTheContainerIsBuiltFromTheModules()
    {
        var systems = new OsModules();
        systems.All.Select(m => m.GetType()).ShouldBe([typeof(WindowsOsModule), typeof(LinuxOsModule)], ignoreOrder: true);
        systems.All.Count(m => m.IsCurrent).ShouldBe(1, "the test machine is one of them");
        typeof(AppContainer).GetInterfaces().ShouldContain(typeof(IAppContainer));
        typeof(AppContainer).Assembly.GetTypes().Where(t => t is { IsClass: true, IsAbstract: false } && typeof(IServiceModule).IsAssignableFrom(t))
            .Count().ShouldBeGreaterThanOrEqualTo(20, "one registration module per area");
    }

    [Fact]
    public async Task TheFileCopierCopiesAndNeverOverwritesWithCreateNew()
    {
        var folder = TestFolders.New("copier-");
        Directory.CreateDirectory(folder);
        try
        {
            var source = Path.Combine(folder, "a.bin");
            var target = Path.Combine(folder, "b.bin");
            await File.WriteAllBytesAsync(source, [1, 2, 3], TestContext.Current.CancellationToken);
            var copier = new FileCopier();

            await copier.CopyAsync(source, target, FileMode.CreateNew, CancellationToken.None);
            (await File.ReadAllBytesAsync(target, TestContext.Current.CancellationToken)).ShouldBe([1, 2, 3]);
            await Should.ThrowAsync<IOException>(() => copier.CopyAsync(source, target, FileMode.CreateNew, CancellationToken.None));

            await File.WriteAllBytesAsync(source, [9], TestContext.Current.CancellationToken);
            await copier.CopyAsync(source, target, FileMode.Create, CancellationToken.None);
            (await File.ReadAllBytesAsync(target, TestContext.Current.CancellationToken)).ShouldBe([9], "Create overwrites");
        }
        finally
        {
            TestFolders.Delete(folder);
        }
    }

    [Fact]
    public void TheTypographyKeepsTheEmphasisRulesOfTheFormerStaticClass()
    {
        var typography = Styled.Typography;
        var auto = new VideoStyle().Identity;
        auto.FontEmphasis = FontEmphasis.Auto;
        (typography.TextWeight(auto), typography.TitleWeight(auto), typography.Italic(auto)).ShouldBe((400, 700, false));
        var boldItalic = new VideoStyle().Identity;
        boldItalic.FontEmphasis = FontEmphasis.BoldItalic;
        (typography.TextWeight(boldItalic), typography.TitleWeight(boldItalic), typography.Italic(boldItalic)).ShouldBe((700, 700, true));
        typography.Wording(ClosingPlatform.YouTube).ShouldBe(ClosingWording.Subscribe);
        typography.Wording(ClosingPlatform.TikTok).ShouldBe(ClosingWording.Follow);
        typography.FindFont(VideoFonts.DefaultId).ShouldNotBeNull().Id.ShouldBe(VideoFonts.DefaultId);
        typography.FindFont(SystemFonts.IdPrefix + "No Such Family 88").ShouldBeNull();
        typography.FindFont(null).ShouldBeNull();
    }

    [Fact]
    public void ThePaletteTokenTableAnswersEveryTokenAndRefusesAnUnknownOne()
    {
        var palette = VideoPalettes.All[0];
        PaletteTokens.All.Select(t => PaletteColors.Value(palette, t))
            .ShouldBe([palette.Background, palette.Surface, palette.Accent, palette.Accent2, palette.Text, palette.Muted], ignoreOrder: true);
        Should.Throw<ArgumentException>(() => PaletteColors.Value(palette, "no-such-token"));
    }

    [Fact]
    public void OnlyATransitionPlaceholderIsFoundByItsTransitionAndASoundIsALaughOrASigh()
    {
        MarkerCatalog.OfTransition(SceneTransitions.Cut).ShouldNotBeNull().Kind.ShouldBe(MarkerKind.Transition);
        MarkerCatalog.OfTransition(string.Empty).ShouldBeNull();
        MarkerCatalog.OfTransition("no-such-transition").ShouldBeNull();
        SpeechDeliveries.Sounds.ShouldBe([SpeechDeliveries.Laugh, SpeechDeliveries.Sigh], ignoreOrder: true);
    }

    [Fact]
    public void TheInstalledFontsAreReadOnceAndKept()
    {
        var fonts = new SystemFonts(new FontFileReader());
        fonts.Installed.ShouldBeSameAs(fonts.Installed);
    }
}
