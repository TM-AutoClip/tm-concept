using Avalonia.Headless.XUnit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using TMConcept.Core.Components;
using TMConcept.Core.Models;
using TMConcept.Core.Music;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Music;
using TMConcept.Desktop.ViewModels;
using TMConcept.Tests.Fakes;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// Music 1 (2 Dec 2026; TODO 2, 3, 7): the chosen music model's settings panel on the "Müzik üret" page is built from the model's declarations
/// only (a row per setting, of its kind, at the saved or recommended value, with its texts), keeps the values per model, says when the model
/// does not understand the interface's language and what it makes of the asked length; the page passes the panel's values with the piece
/// and keeps them in the database. Fake music models: nothing runs.
/// </summary>
public sealed class MusicSettingsPanelTests
{
    private static readonly CatalogModel Entry = new()
    {
        Provider = ModelProviders.Local, Id = "fake-music", Name = "Fake music", Capabilities = ModelCapability.Music,
    };

    private static readonly MusicAbilities EnglishTwenty = new(20, MusicAbilities.NoShortest, MusicLengthKind.Asked, MusicAbilities.EnglishOnly);

    private static FakeLengthGenerator Generator(IMusicAbilities? abilities = null) => new(Entry)
    {
        Abilities = abilities,
        Declare = m =>
        {
            m.AddNumber("steps", 10, 200, 5, 0, 50);
            m.AddChoice("meter", "4", "2", "3", "4", "6");
            m.AddToggle("fast", false);
        },
    };

    private static (MusicSettingsViewModel Panel, FakeMusicSettingRows Rows) Panel(FakeLengthGenerator generator, string language)
    {
        var text = new Localizer(NullLogger<Localizer>.Instance);
        text.Use(language);
        var rows = new FakeMusicSettingRows();
        var panel = new MusicSettingsViewModel(new MusicSettingRowMaker(text), new MusicModelSettings(rows), new FakeOneGenerator(generator), new MusicLengthPlanner(),
            text, NullLogger<MusicSettingsViewModel>.Instance);
        return (panel, rows);
    }

    [Fact]
    public async Task ThePanelIsBuiltFromTheDeclarationsAtTheirRecommendedValues()
    {
        var (panel, _) = Panel(Generator(), "tr");

        await panel.ShowAsync(Entry, 60, words: false);

        panel.HasModel.ShouldBeTrue();
        panel.HasRows.ShouldBeTrue();
        panel.Empty.ShouldBeFalse();
        panel.Rows.Select(r => r.GetType()).ShouldBe([typeof(NumberSettingRowViewModel), typeof(ChoiceSettingRowViewModel), typeof(ToggleSettingRowViewModel)]);
        panel.Rows.Select(r => (r.Key, r.Value)).ShouldBe([("steps", "50"), ("meter", "4"), ("fast", "false")]);
        panel.Rows.ShouldAllBe(r => r.IsRecommended);
        var steps = (NumberSettingRowViewModel)panel.Rows[0];
        (steps.Min, steps.Max, steps.Step, steps.Format).ShouldBe((10, 200, 5, "0"));
        steps.Name.ShouldBe("Adım sayısı", "the setting's own text");
        steps.Description.ShouldNotBeNullOrWhiteSpace();
        steps.RecommendedText.ShouldBe("önerilen: 50");
        ((ChoiceSettingRowViewModel)panel.Rows[1]).Options.Select(o => o.Value).ShouldBe(["2", "3", "4", "6"]);

        steps.Number = 250;
        steps.Value.ShouldBe("200", "a value beyond the range goes to its end");
        steps.IsRecommended.ShouldBeFalse();
        panel.ResetAll();
        panel.Values.Values.ShouldBe(new Dictionary<string, string> { ["steps"] = "50", ["meter"] = "4", ["fast"] = "false" });
    }

    [Fact]
    public async Task TheValuesAreKeptPerModelAndShownTheNextTime()
    {
        var (panel, rows) = Panel(Generator(), "tr");
        await panel.ShowAsync(Entry, 60, words: false);
        ((NumberSettingRowViewModel)panel.Rows[0]).Number = 120;
        ((ToggleSettingRowViewModel)panel.Rows[2]).On = true;

        await panel.SaveAsync();
        await panel.ShowAsync(null, 60, words: false);
        panel.HasModel.ShouldBeFalse();
        panel.Rows.ShouldBeEmpty();
        await panel.ShowAsync(Entry, 60, words: false);

        rows.Saved[ModelBase.KeyOf(Entry)].ShouldBe(new Dictionary<string, string> { ["steps"] = "120", ["meter"] = "4", ["fast"] = "true" });
        panel.Rows.Select(r => r.Value).ShouldBe(["120", "4", "true"]);
    }

    [Theory]
    [InlineData("tr", true)]
    [InlineData("en", false)]
    public async Task AModelThatUnderstandsOnlyEnglishGetsTheLanguageNoteInTurkish(string language, bool note)
    {
        var (panel, _) = Panel(Generator(EnglishTwenty), language);

        await panel.ShowAsync(Entry, 60, words: false);

        panel.LanguageNote.Length.ShouldBe(note ? panel.LanguageNote.Length : 0);
        if (note)
        {
            panel.LanguageNote.ShouldBe("Bu model istemi yalnız İngilizce anlar. İstemi İngilizce yazın; bilmiyorsanız çeviri kullanın.");
        }

        var (any, _) = Panel(Generator(), language);
        await any.ShowAsync(Entry, 60, words: false);
        any.LanguageNote.ShouldBeEmpty("a model that understands any language");
    }

    [Fact]
    public async Task TheLengthNoteSaysTheModelsLongestAndHowManyPiecesAreJoined()
    {
        var (panel, _) = Panel(Generator(EnglishTwenty), "tr");

        await panel.ShowAsync(Entry, 60, words: false);
        panel.LengthNote.ShouldBe("Bu model istenen uzunluğu yapar; tek seferde en çok 20 sn. 60 sn: 4 parça üretilip 2 sn yumuşak geçişle birleştirilir.");
        panel.SetSeconds(20, words: false);
        panel.LengthNote.ShouldBe("Bu model istenen uzunluğu yapar; tek seferde en çok 20 sn.");

        var (song, _) = Panel(Generator(new MusicAbilities(120, MusicAbilities.NoShortest, MusicLengthKind.Own, MusicAbilities.AnyLanguage) { JoinsPieces = false }), "tr");
        await song.ShowAsync(Entry, 300, words: false);
        song.LengthNote.ShouldEndWith("Bu modelin parçaları birleştirilmez: 120 sn yapılır, daha uzun bir video bu parçayı döngüyle uzatır.");
    }

    [Fact]
    public async Task WrittenWordsAreSungOnceSoTheNoteSaysOnePieceAndTheLoop()
    {
        // Review of music 1: SongGeneration base (150 s at once) with words for 300 s makes one piece; the note promised pieces that never came.
        var singer = new MusicAbilities(150, MusicAbilities.NoShortest, MusicLengthKind.Own, MusicAbilities.EnglishOnly) { Lyrics = true };
        var (panel, _) = Panel(Generator(singer), "tr");
        const string Own = "Bu model uzunluğu kendisi seçer (en çok 150 sn); kısa kalırsa ücretsiz modelde ek parça üretilip birleştirilir.";

        await panel.ShowAsync(Entry, 300, words: true);
        panel.LengthNote.ShouldBe(Own + " Sözler bir kez söylenir, parçalar birleştirilmez: 150 sn yapılır, daha uzun bir video bu parçayı döngüyle uzatır.");

        panel.SetSeconds(300, words: false);
        panel.LengthNote.ShouldBe(Own + " 300 sn: 3 parça üretilip 2 sn yumuşak geçişle birleştirilir.", "without words the same model joins pieces");

        var (instrumental, _) = Panel(Generator(EnglishTwenty), "tr");
        await instrumental.ShowAsync(Entry, 60, words: true);
        instrumental.LengthNote.ShouldEndWith("60 sn: 4 parça üretilip 2 sn yumuşak geçişle birleştirilir.", Case.Sensitive, "a model that sings nothing joins whatever is written");
    }

    [Fact]
    public async Task AModelWithoutSettingsSaysSo()
    {
        var (panel, rows) = Panel(new FakeLengthGenerator(Entry), "tr");

        await panel.ShowAsync(Entry, 60, words: false);
        await panel.SaveAsync();

        panel.Empty.ShouldBeTrue();
        panel.Rows.ShouldBeEmpty();
        rows.Saved.ShouldBeEmpty("nothing to keep");
    }

    [AvaloniaFact]
    public async Task OnePieceOfAFreeModelThatJoinsAsksForFfmpegToMeasureIt()
    {
        // Review of music 1: SongGeneration or YuE without words, 60 s in one piece: ffmpeg measures it and joins another piece when it is short;
        // the page asked for ffmpeg only for more than one piece, so a short piece stayed short.
        var generator = new FakeLengthGenerator(Entry)
        {
            Abilities = new MusicAbilities(150, MusicAbilities.NoShortest, MusicLengthKind.Own, MusicAbilities.EnglishOnly),
        };
        var ffmpeg = new FakeComponent(ComponentCodes.Ffmpeg, ready: false);
        using var h = new DesktopHarness(s =>
        {
            s.AddSingleton<TMConcept.Desktop.Dialogs.IConfirmDialog>(new FakeConfirm());
            s.RemoveAll<IComponentSource>();
            s.AddSingleton<IComponentSource>(new FakeComponents(ffmpeg));
            s.RemoveAll<IMusicGenerators>();
            s.AddSingleton<IMusicGenerators>(new FakeListedGenerator(generator, Entry));
            s.RemoveAll<IMusicJoiner>();
            s.AddSingleton<IMusicJoiner>(new FakeMusicJoiner());
        });
        await FirstRunTests.CreateAsync(h);
        var page = h.Get<MusicViewModel>();
        await page.ActivateAsync();
        page.Generate.Model = page.Generate.Models.Single(m => m.Key == ModelBase.KeyOf(Entry));
        await page.SettingsLoading;
        page.Composer.Prompt = "calm strings";

        await page.GenerateCommand.ExecuteAsync(null);

        ffmpeg.Installs.ShouldBe(1, "one piece, but measured: ffmpeg is made ready before it is made");
        generator.Requests.ShouldHaveSingleItem().Seconds.ShouldBe(60);
        page.Pieces.ShouldHaveSingleItem();
    }

    [AvaloniaFact]
    public async Task APieceMadeAtOnceAsksForFfmpegTooBecauseEveryPieceIsLevelled()
    {
        // Music 5: every made piece is levelled with ffmpeg (measured loudness, one gain under a true-peak ceiling), also one the model makes
        // at once and nothing measures or joins; ffmpeg is made ready with the model, in the same confirmation.
        var generator = new FakeLengthGenerator(Entry)
        {
            Abilities = new MusicAbilities(600, MusicAbilities.NoShortest, MusicLengthKind.Asked, MusicAbilities.EnglishOnly),
        };
        var ffmpeg = new FakeComponent(ComponentCodes.Ffmpeg, ready: false);
        var level = new FakeMusicLevel();
        using var h = new DesktopHarness(s =>
        {
            s.AddSingleton<TMConcept.Desktop.Dialogs.IConfirmDialog>(new FakeConfirm());
            s.RemoveAll<IComponentSource>();
            s.AddSingleton<IComponentSource>(new FakeComponents(ffmpeg));
            s.RemoveAll<IMusicGenerators>();
            s.AddSingleton<IMusicGenerators>(new FakeListedGenerator(generator, Entry));
            s.RemoveAll<IMusicLevel>();
            s.AddSingleton<IMusicLevel>(level);
        });
        await FirstRunTests.CreateAsync(h);
        var page = h.Get<MusicViewModel>();
        await page.ActivateAsync();
        page.Generate.Model = page.Generate.Models.Single(m => m.Key == ModelBase.KeyOf(Entry));
        await page.SettingsLoading;
        page.Composer.Prompt = "calm strings";

        await page.GenerateCommand.ExecuteAsync(null);

        ffmpeg.Installs.ShouldBe(1, "one piece made at once, still levelled: ffmpeg is made ready before it is made");
        generator.Requests.ShouldHaveSingleItem().Seconds.ShouldBe(60);
        level.Levelled.ShouldHaveSingleItem();
        page.Pieces.ShouldHaveSingleItem();
    }

    [AvaloniaFact]
    public async Task ThePagePassesThePanelsValuesWithThePieceAndKeepsThemInTheDatabase()
    {
        var generator = Generator(EnglishTwenty);
        using var h = new DesktopHarness(s =>
        {
            // ffmpeg counts as installed: 60 s of a 20 s model are joined (the fake lengths and joiner below, no ffmpeg runs).
            s.RemoveAll<IComponentSource>();
            s.AddSingleton<IComponentSource>(new FakeComponents(new FakeComponent(ComponentCodes.Ffmpeg, ready: true)));
            s.RemoveAll<IMusicGenerators>();
            s.AddSingleton<IMusicGenerators>(new FakeListedGenerator(generator, Entry));
            s.RemoveAll<IMusicJoiner>();
            s.AddSingleton<IMusicJoiner>(new FakeMusicJoiner());
        });
        await FirstRunTests.CreateAsync(h);
        h.Get<IAppText>().Use("tr");
        var page = h.Get<MusicViewModel>();
        await page.ActivateAsync();
        page.Generate.Model = page.Generate.Models.Single(m => m.Key == ModelBase.KeyOf(Entry));
        await page.SettingsLoading;
        page.Settings.Rows.Count.ShouldBe(3, "the chosen model's settings under the model choice");
        page.Settings.LanguageNote.ShouldNotBeEmpty("the interface is Turkish, the model understands English only");
        page.EstimateText.ShouldEndWith("4 parça");
        ((NumberSettingRowViewModel)page.Settings.Rows[0]).Number = 80;
        page.Composer.Prompt = "calm strings";

        await page.GenerateCommand.ExecuteAsync(null);

        generator.Requests.Count.ShouldBe(4, "60 s of a 20 s model");
        generator.Requests.ShouldAllBe(r => r.Settings != null && r.Settings.Values["steps"] == "80");
        var saved = await h.Get<IMusicSettingRows>().GetAsync(ModelBase.KeyOf(Entry), CancellationToken.None);
        saved.ShouldNotBeNull()["steps"].ShouldBe("80", "kept in the database for the next time and for a video");
        page.Pieces.ShouldHaveSingleItem();
    }
}
