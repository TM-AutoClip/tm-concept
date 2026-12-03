using Avalonia.Headless.XUnit;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using TMConcept.Core.Chat;
using TMConcept.Core.Keys;
using TMConcept.Core.Models;
using TMConcept.Core.Music;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Profiles;
using TMConcept.Core.Runs;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Startup;
using TMConcept.Desktop.ViewModels;
using TMConcept.Tests.Providers;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// Music 2 (3 Dec 2026; TODO "Müzik üretimi detaylı istem" (1)): the music prompt form shows only the fields the chosen model reads (the
/// negative prompt only for AudioLDM 2, the key not for ACE-Step, whose key is a setting), "Sözlü" only for a model that sings, the model's tags
/// as buttons by their names on screen that go to the cursor, the words coloured as the model reads them with a note for unknown tags, the
/// genre's tempo range for an empty tempo, the prompt exactly as it is sent, and "İngilizceye çevir" with the profile's concept model (fake
/// chat: no request leaves).
/// </summary>
public sealed class MusicComposerTests
{
    private const string Secret = "sk-ant-test";

    [AvaloniaFact]
    public void OnlyTheFieldsTheModelReadsAreShown()
    {
        using var h = new DesktopHarness();
        h.Get<IAppText>().Use("tr");
        var form = h.Get<IMusicFormFactory>().Composer();

        form.Show(Model(h, "audioldm2-large"));
        form.ShowNegative.ShouldBeTrue();
        form.NegativeHint.ShouldContain("Low quality.");
        form.Details.ShowExclusions.ShouldBeTrue();
        form.Details.ShowTempo.ShouldBeTrue();
        form.Details.ShowKey.ShouldBeFalse();
        form.Details.ShowStructure.ShouldBeFalse();
        form.CanSing.ShouldBeFalse();
        form.CanTranslate.ShouldBeTrue("the interface is Turkish, AudioLDM 2 reads English only");

        form.Show(Model(h, "musicgen-small"));
        form.ShowNegative.ShouldBeFalse("MusicGen takes no negative prompt");
        form.Details.ShowExclusions.ShouldBeFalse();
        form.Details.ShowKey.ShouldBeTrue();

        form.Show(Model(h, "ace-step-1.5"));
        form.Details.ShowKey.ShouldBeFalse("ACE-Step's key is one of its settings");
        form.Details.ShowStructure.ShouldBeTrue();
        form.CanSing.ShouldBeTrue();
        form.Details.ShowVocal.ShouldBeFalse("no voice for an instrumental piece");
        form.WithWords = true;
        form.ShowWords.ShouldBeTrue();
        form.Details.ShowVocal.ShouldBeTrue();
        form.Words.HasLanguages.ShouldBeTrue();
        form.Words.Language!.Value.ShouldBe("tr", "ACE-Step sings Turkish, the interface's language");

        form.Show(Model(h, "program-score"));
        form.CanTranslate.ShouldBeFalse("the app's composer reads Turkish words");
        form.CanSing.ShouldBeFalse();
        form.ShowWords.ShouldBeFalse();

        form.Show(null);
        form.Details.HasFields.ShouldBeFalse();
        form.Preview.ShouldBe(h.Get<IAppText>()["music.preview.nomodel"]);
    }

    [AvaloniaFact]
    public void TheModelsTagsGoToTheCursorAndTheWordsAreColouredAsTheModelReadsThem()
    {
        using var h = new DesktopHarness();
        var text = h.Get<IAppText>();
        text.Use("tr");
        var form = h.Get<IMusicFormFactory>().Composer();
        form.Show(Model(h, "ace-step-1.5"));
        form.WithWords = true;

        var chorus = form.Words.Tags.Single(t => t.Written == "[Chorus]");
        chorus.Insert.ShouldBe("[koro]", "the developer's example: the tag by its Turkish name");
        form.Words.Tags.ShouldContain(t => t.Insert == "[yükselerek]" && t.Written == "[building energy]");
        form.Words.Insert(chorus);
        form.Words.Lyrics.ShouldBe("[koro]\n");
        form.Words.Caret.ShouldBe(7);
        form.Words.Lyrics += "Dağlar dağlar";
        form.Words.Caret = form.Words.Lyrics.Length;
        form.Words.Insert(form.Words.Tags.Single(t => t.Written == "[Verse]"));
        form.Words.Lyrics.ShouldBe("[koro]\nDağlar dağlar\n[kıta]\n", "a tag goes on a line of its own");

        form.Words.Lyrics = "[koro]\nDağlar\n[bilinmez]\nhey";
        form.Words.Lines.Count.ShouldBe(4);
        form.Words.Lines[0].Pieces.ShouldHaveSingleItem().Tag.ShouldBeTrue();
        form.Words.Lines[1].Pieces.ShouldHaveSingleItem().Text.ShouldBe("Dağlar");
        form.Words.Lines[2].Pieces.ShouldHaveSingleItem().Unknown.ShouldBeTrue();
        form.Words.UnknownNote.ShouldBe(text.Format("music.lyrics.unknown.kept", "[bilinmez]"), "ACE-Step reads it as text");
        form.Composed!.Lyrics.ShouldBe("[Chorus]\nDağlar\n[bilinmez]\nhey");

        form.Show(Model(h, "songgeneration-v2-medium"));
        form.Words.UnknownNote.ShouldBe(text.Format("music.lyrics.unknown.dropped", "[bilinmez]"), "SongGeneration's list is fixed");
        form.Composed!.Lyrics.ShouldBe("[chorus]\nDağlar\n\nhey");
    }

    [AvaloniaFact]
    public void AnEmptyTempoShowsTheGenresRangeAndThePreviewIsWhatIsSent()
    {
        using var h = new DesktopHarness();
        var text = h.Get<IAppText>();
        text.Use("tr");
        var form = h.Get<IMusicFormFactory>().Composer();
        var audioLdm = Model(h, "audioldm2-large");
        form.Show(audioLdm);
        form.Prompt = "çöl gecesi";
        form.Details.TempoHint.ShouldBe(text["music.tempo.free"]);

        form.Details.Genre = form.Details.Genres.Single(g => g.Value == "electronic");
        form.Details.Subgenres.Select(s => s.Value).ShouldContain("techno");
        form.Details.TempoHint.ShouldBe(text.Format("music.tempo.genre", 110, 130));
        form.Details.Subgenre = form.Details.Subgenres.Single(s => s.Value == "techno");
        form.Details.TempoHint.ShouldBe(text.Format("music.tempo.genre", 125, 140), "the subgenre's own range");
        form.Details.Moods.Single(m => m.Word == "mysterious").On = true;
        form.Details.ExcludedEntry = "drums";
        form.Details.AddExcluded();

        var sent = audioLdm.Compose(form.Form, form.TagNames, 0, h.Get<IMusicLyricsReader>());
        form.Composed!.Text.ShouldBe(sent.Text);
        form.Composed.Negative.ShouldBe("Low quality., drums");
        sent.Text.ShouldBe("çöl gecesi, electronic, techno, mysterious, 125-140 BPM, " + MusicPromptStyleBase.InstrumentalNote);
        form.Preview.ShouldStartWith(sent.Text);
        form.Preview.ShouldContain(text.Format("music.preview.negative", "Low quality., drums"));

        // A form kept and shown again is the same form.
        var again = h.Get<IMusicFormFactory>().Composer();
        again.Show(audioLdm);
        again.Load(form.Form);
        audioLdm.Compose(again.Form, again.TagNames, 0, h.Get<IMusicLyricsReader>()).ShouldBe(sent);
        again.Details.ExcludedThemes.Select(t => t.Value).ShouldBe(["drums"]);
        again.Details.Subgenre.ShouldNotBeNull().Value.ShouldBe("techno");
    }

    [AvaloniaFact]
    public void AFormReadBeforeItsModelIsShownKeepsItsWordsLanguageAndVoice()
    {
        // Review of music 2: the page reads its last form while the settings panel still loads the model; the saved language was lost (the
        // list was empty) and the interface's came back. A model's own voices (SongGeneration: female / male) keep a choice by its text.
        using var h = new DesktopHarness();
        h.Get<IAppText>().Use("tr");
        var form = h.Get<IMusicFormFactory>().Composer();
        form.Load(new MusicPromptForm { Prompt = "x", Instrumental = false, Lyrics = "[Verse]\nla", LyricsLanguage = "en", Vocal = "female" });

        form.Show(Model(h, "ace-step-1.5"));
        form.Words.Language.ShouldNotBeNull().Value.ShouldBe("en", "the saved language, not the interface's Turkish");
        form.Composed.ShouldNotBeNull().LyricsLanguage.ShouldBe("en");
        form.Details.Vocal.ShouldNotBeNull().Value.ShouldBeEmpty("ACE-Step's voices are the form's: no \"female\" among them yet");

        form.Show(Model(h, "songgeneration-v2-medium"));
        form.Details.Vocals.Select(v => v.Value).ShouldBe([string.Empty, "female", "male"], "the README's gender words");
        form.Details.Vocal.ShouldNotBeNull().Value.ShouldBe("female", "the loaded form's voice, chosen once a list has it");
        form.Composed.ShouldNotBeNull().Text.ShouldStartWith("x, female");

        form.Show(Model(h, "ace-step-1.5"));
        form.Details.Vocal.ShouldNotBeNull().Value.ShouldBe("female vocal", "kept by its text on screen");

        // A language no shown model sings yet waits for one; a language the user picks replaces it.
        var other = h.Get<IMusicFormFactory>().Composer();
        other.Load(new MusicPromptForm { Prompt = "x", Instrumental = false, Lyrics = "la", LyricsLanguage = "ja" });
        other.Show(Model(h, "yue-v1-exl2"));
        other.Words.Language.ShouldNotBeNull().Value.ShouldBe("en", "YuE sings English only");
        other.Show(Model(h, "ace-step-1.5"));
        other.Words.Language.ShouldNotBeNull().Value.ShouldBe("ja", "the form's language, once a model sings it");
        var third = h.Get<IMusicFormFactory>().Composer();
        third.Load(new MusicPromptForm { Prompt = "x", Instrumental = false, Lyrics = "la", LyricsLanguage = "ja" });
        third.Show(Model(h, "songgeneration-base-new"));
        third.Words.Language.ShouldNotBeNull().Value.ShouldBe("zh", "base-new sings Chinese and English: its first");
        third.Words.Language = third.Words.Languages.Single(l => l.Value == "en");
        third.Show(Model(h, "ace-step-1.5"));
        third.Words.Language.ShouldNotBeNull().Value.ShouldBe("en", "the user's own choice stands");
    }

    [AvaloniaFact]
    public async Task Lyria35IsAskedThePlannedLengthAndThePreviewShowsIt()
    {
        // Review of music 2: Lyria 3.5 reads its length only in the prompt; the page tells the form the planned length.
        using var h = new DesktopHarness();
        await FirstRunTests.CreateAsync(h);
        var page = h.Get<MusicViewModel>();
        await page.ActivateAsync();
        page.Generate.Model = page.Generate.Models.Single(m => m.Model.Provider == "google" && m.Model.Id == "lyria-3.5");
        await page.SettingsLoading;
        page.Composer.Prompt = "folk";
        page.Seconds = 90;
        page.Composer.Seconds.ShouldBe(90);
        page.Composer.Composed.ShouldNotBeNull().Text.ShouldBe("folk, a 90-second piece, " + MusicPromptStyleBase.InstrumentalNote);
        page.Composer.Preview.ShouldStartWith(page.Composer.Composed.Text);

        page.Seconds = 300;
        page.Composer.Seconds.ShouldBe(MusicGenerationRules.SongSeconds, "one song of its own longest; a longer video loops it");
    }

    [AvaloniaFact]
    public async Task TranslateAsksTheProfilesConceptModelOnceAndUndoPutsTheTextsBack()
    {
        var fake = new FakeChat().Answer(r => new ChatResponse("{\"items\": [\"a mysterious desert night\", \"ancient Egypt\"]}",
            new ChatUsage(200, 0, 0, 40), null, "end_turn", "req-1"));
        using var h = new DesktopHarness(s => s.AddSingleton<IChatClientFactory>(fake));
        await FirstRunTests.CreateAsync(h);
        var profile = new Profile { Name = "Egypt", ContentLanguage = ContentLanguages.English, ConceptText = "Ancient Egypt." };
        await h.Get<IProfileStore>().SaveAsync(profile, CancellationToken.None);
        await h.Get<IAppSession>().SelectProfileAsync(profile, CancellationToken.None);
        var key = new ApiKey { Provider = "anthropic", Label = "mine", Secret = Secret };
        await h.Get<IApiKeyStore>().SaveAsync(key, CancellationToken.None);
        await h.Get<IStepModelStore>().SaveAsync(new StepModelChoice
        {
            Step = PipelineSteps.Concepts, ProfileId = profile.Id, Provider = "anthropic", Model = "claude-haiku-5-5", KeyId = key.Id,
        }, CancellationToken.None);
        h.Get<IAppText>().Use("tr");
        var form = h.Get<IMusicFormFactory>().Composer();
        form.Show(Model(h, "musicgen-small"));
        form.Prompt = "gizemli bir çöl gecesi";
        form.Details.FocusEntry = "antik Mısır";
        form.Details.AddFocus();
        form.Words.Lyrics = "sözler çevrilmez";

        await form.TranslateCommand.ExecuteAsync(null);

        var request = fake.Requests.ShouldHaveSingleItem();
        fake.Models.Single().Id.ShouldBe("claude-haiku-5-5", "the profile's concept model");
        fake.KeysUsed.Single().ShouldBe(Secret);
        request.User.ShouldContain("gizemli bir çöl gecesi");
        request.User.ShouldContain("antik Mısır");
        request.User.ShouldNotContain("sözler", Case.Sensitive, "the words to sing are never translated");
        form.Prompt.ShouldBe("a mysterious desert night");
        form.Details.FocusThemes.Select(t => t.Value).ShouldBe(["ancient Egypt"]);
        form.CanUndoTranslation.ShouldBeTrue();
        form.TranslateNote.ShouldNotBeEmpty();
        var run = (await h.Get<IRunStore>().ListAsync(DateTimeOffset.UtcNow.AddHours(-1), CancellationToken.None)).ShouldHaveSingleItem();
        run.Kind.ShouldBe(RunKind.MusicTranslation);
        run.Status.ShouldBe(RunStatus.Succeeded);
        run.ActualUsd.ShouldBeGreaterThan(0, "the month's spending counts the call");

        form.UndoTranslation();
        form.Prompt.ShouldBe("gizemli bir çöl gecesi");
        form.Details.FocusThemes.Select(t => t.Value).ShouldBe(["antik Mısır"]);
    }

    [AvaloniaFact]
    public async Task AnIncompleteTranslationChangesNothing()
    {
        var fake = new FakeChat().Answer(_ => new ChatResponse("{\"items\": [\"only one\"]}", new ChatUsage(200, 0, 0, 10), null, "end_turn", "req-1"));
        using var h = new DesktopHarness(s => s.AddSingleton<IChatClientFactory>(fake));
        await FirstRunTests.CreateAsync(h);
        var profile = new Profile { Name = "Egypt", ContentLanguage = ContentLanguages.English, ConceptText = "Ancient Egypt." };
        await h.Get<IProfileStore>().SaveAsync(profile, CancellationToken.None);
        await h.Get<IAppSession>().SelectProfileAsync(profile, CancellationToken.None);
        var key = new ApiKey { Provider = "anthropic", Label = "mine", Secret = Secret };
        await h.Get<IApiKeyStore>().SaveAsync(key, CancellationToken.None);
        await h.Get<IStepModelStore>().SaveAsync(new StepModelChoice
        {
            Step = PipelineSteps.Concepts, ProfileId = profile.Id, Provider = "anthropic", Model = "claude-haiku-5-5", KeyId = key.Id,
        }, CancellationToken.None);
        var form = h.Get<IMusicFormFactory>().Composer();
        form.Show(Model(h, "musicgen-small"));
        form.Prompt = "gizemli";
        form.Negative = "gürültü";

        await form.TranslateCommand.ExecuteAsync(null);

        form.Prompt.ShouldBe("gizemli");
        form.Negative.ShouldBe("gürültü");
        form.CanUndoTranslation.ShouldBeFalse();
        form.TranslateNote.ShouldNotBeEmpty("the reason is shown");
        var run = (await h.Get<IRunStore>().ListAsync(DateTimeOffset.UtcNow.AddHours(-1), CancellationToken.None)).ShouldHaveSingleItem();
        run.Status.ShouldBe(RunStatus.Failed);
        run.Error.ShouldBe("parse");
    }

    [AvaloniaFact]
    public async Task ThePageShowsTheFormOfTheChosenModel()
    {
        using var h = new DesktopHarness();
        await FirstRunTests.CreateAsync(h);
        h.Get<IAppText>().Use("tr");
        var page = h.Get<MusicViewModel>();
        await page.ActivateAsync();
        var view = new TMConcept.Desktop.Views.MusicView { DataContext = page };
        var window = new Avalonia.Controls.Window { Content = view, Width = 1280, Height = 900 };
        h.Get<ILanguageResources>().Attach(window.Resources.MergedDictionaries);
        window.Show();

        page.Generate.Model = page.Generate.Models.Single(m => m.Model.Id == "audioldm2-large");
        await page.SettingsLoading;
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        Shown<Avalonia.Controls.TextBox>(view, "MusicNegative").ShouldBeTrue("AudioLDM 2 takes a negative prompt");
        Shown<Avalonia.Controls.CheckBox>(view, "MusicWithWords").ShouldBeFalse("AudioLDM 2 does not sing");
        Shown<Avalonia.Controls.Button>(view, "MusicTranslate").ShouldBeTrue("the interface is Turkish, the model reads English");
        page.Composer.Prompt = "çöl gecesi";
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        Control<Avalonia.Controls.SelectableTextBlock>(view, "MusicPreview").Text.ShouldBe(page.Composer.Preview);

        page.Generate.Model = page.Generate.Models.Single(m => m.Model.Id == "ace-step-1.5");
        await page.SettingsLoading;
        page.Composer.WithWords = true;
        page.Composer.Words.Lyrics = "[koro]\nDağlar";
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        Shown<Avalonia.Controls.TextBox>(view, "MusicNegative").ShouldBeFalse();
        Shown<Avalonia.Controls.TextBox>(view, "MusicLyrics").ShouldBeTrue();
        Avalonia.VisualTree.VisualExtensions.GetVisualDescendants(view).OfType<Avalonia.Controls.Button>()
            .ShouldContain(b => b.Content as string == "[koro]", "the model's tags as buttons by their Turkish names");
        Avalonia.VisualTree.VisualExtensions.GetVisualDescendants(view).OfType<Avalonia.Controls.TextBlock>()
            .ShouldContain(t => t.Text == "[koro]" && t.Classes.Contains("lyric-tag"), "the tag is coloured in the words");
        window.Close();
    }

    private static T Control<T>(Avalonia.Visual view, string name)
        where T : Avalonia.Controls.Control =>
        Avalonia.VisualTree.VisualExtensions.GetVisualDescendants(view).OfType<T>().Single(c => c.Name == name);

    private static bool Shown<T>(Avalonia.Visual view, string name)
        where T : Avalonia.Controls.Control =>
        Avalonia.VisualTree.VisualExtensions.GetVisualDescendants(view).OfType<T>().FirstOrDefault(c => c.Name == name) is { IsEffectivelyVisible: true };

    private static IMusicModel Model(DesktopHarness h, string id)
    {
        var entry = h.Get<IModelCatalog>().Find(ModelProviders.Local, id).ShouldNotBeNull(id);
        return h.Get<IMusicGenerators>().For(entry).ShouldNotBeNull(id).Model(entry);
    }
}
