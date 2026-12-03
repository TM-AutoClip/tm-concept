using Avalonia.Headless.XUnit;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using TMConcept.Core.Models;
using TMConcept.Core.Music;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// Music 4 (3 Dec 2026; TODO "Müzik üretimi" (6)): every music model of the catalog, as the app's generators give it, gets a guide for the
/// video's coding model written from its own data only (its name, prompt languages and layout, the details it reads, its length and every
/// setting with its recommended value), and the app's guide maker gives the same with the saved values and asks only fields the model reads.
/// Review of music 4: the guide's singing line follows the video's form through the app's one rule (<see cref="IMusicProducer.Sung"/>), for an
/// instrumental form and for a form with words alike. Nothing runs.
/// </summary>
public sealed class MusicGuideContractTests
{
    [AvaloniaFact]
    public async Task EveryMusicModelsGuideComesFromItsOwnData()
    {
        using var app = new DesktopHarness();
        await FirstRunTests.CreateAsync(app);
        var generators = app.Services.GetServices<IAudioGenerator>().ToList();
        var writer = app.Get<IMusicModelGuide>();
        var pieces = app.Get<IMusicPieceFormat>();
        var guides = app.Get<IVideoMusicGuides>();
        var producer = app.Get<IMusicProducer>();
        var instrumental = new MusicPromptForm();
        var worded = new MusicPromptForm { Instrumental = false, Lyrics = "[Verse]\nla la" };
        var music = app.Get<IModelCatalog>().All.Where(m => m.Capabilities.HasFlag(ModelCapability.Music)).ToList();
        music.Count.ShouldBeGreaterThan(10, "every local family and online model of the catalog");

        foreach (var entry in music)
        {
            var key = ModelBase.KeyOf(entry);
            var model = generators.Single(g => g.Handles(entry, AudioKind.Music)).Model(entry);
            var text = writer.Write(model, MusicSettingValues.Recommended, sung: false);
            var abilities = model.Abilities;

            model.PromptLayout.Trim().Length.ShouldBeGreaterThan(0, key);
            text.ShouldStartWith("Music model: " + model.Name + ". ", Case.Sensitive, key);
            text.ShouldContain("- Prompt layout: " + model.PromptLayout + ".\n", Case.Sensitive, key);
            text.ShouldContain("- Prompt language: " + (abilities.PromptLanguages.Count == 0 ? "any language" : string.Join(", ", abilities.PromptLanguages)),
                Case.Sensitive, key);
            text.ShouldContain(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"- Length: up to {abilities.MaxSeconds} s in one run, "),
                Case.Sensitive, key);
            text.ShouldContain("- Singing: instrumental, no singing.\n", Case.Sensitive, key);
            text.Split('\n', StringSplitOptions.RemoveEmptyEntries).Length.ShouldBe(7, key + ": the same short guide for every model");
            foreach (var setting in model.Settings)
            {
                text.ShouldContain("(recommended " + (setting.Recommended.Length == 0 ? "auto" : setting.Recommended) + ")", Case.Sensitive, key + " " + setting.Key);
            }

            (pieces.Writable(abilities.Fields) & ~abilities.Fields).ShouldBe(MusicPromptField.None, key + ": only details the model reads are asked");
            var guide = (await guides.ForAsync(entry, instrumental, TestContext.Current.CancellationToken)).ShouldNotBeNull(key);
            guide.Text.ShouldBe(text, key + ": nothing saved = the recommended values; the form's default is instrumental");
            guide.Fields.ShouldBe(pieces.Writable(abilities.Fields), key);
            guide.Ask.ShouldBe(pieces.Ask(guide.Fields), key);

            // A form with words: the guide says singing exactly when the app's one rule makes the piece sing.
            var sung = producer.Sung(entry, worded.Instrumental, worded.Lyrics);
            var wordedGuide = (await guides.ForAsync(entry, worded, TestContext.Current.CancellationToken)).ShouldNotBeNull(key);
            wordedGuide.Text.ShouldBe(writer.Write(model, MusicSettingValues.Recommended, sung), key);
            wordedGuide.Text.Contains("- Singing: the piece is sung in ", StringComparison.Ordinal).ShouldBe(sung, key);
            if (sung)
            {
                wordedGuide.Text.ShouldContain("; one piece, a longer video loops it.\n", Case.Sensitive, key + ": a sung piece is one piece");
            }
        }

        music.Select(m => producer.Sung(m, false, "[Verse]\nla la")).ShouldContain(true, "the catalog has models that sing");
    }

    [AvaloniaFact]
    public async Task TheGuideSaysTheSavedSettings()
    {
        using var app = new DesktopHarness();
        await FirstRunTests.CreateAsync(app);
        var generators = app.Services.GetServices<IAudioGenerator>().ToList();
        var entry = app.Get<IModelCatalog>().All.Where(m => m.Capabilities.HasFlag(ModelCapability.Music))
            .Select(m => (Entry: m, Model: generators.Single(g => g.Handles(m, AudioKind.Music)).Model(m)))
            .First(m => m.Model.Settings.OfType<INumberMusicSetting>().Any());
        var setting = entry.Model.Settings.OfType<INumberMusicSetting>().First();
        var saved = setting.Normalize(setting.Max.ToString(System.Globalization.CultureInfo.InvariantCulture));
        await app.Get<IMusicModelSettings>().SaveAsync(entry.Model,
            new MusicSettingValues(new Dictionary<string, string>(StringComparer.Ordinal) { [setting.Key] = saved }), TestContext.Current.CancellationToken);

        var guide = (await app.Get<IVideoMusicGuides>().ForAsync(entry.Entry, new MusicPromptForm(), TestContext.Current.CancellationToken)).ShouldNotBeNull();

        guide.Text.ShouldContain(" " + saved + " (recommended " + setting.Recommended + ")", Case.Sensitive, "the value the piece is made with");
    }
}
