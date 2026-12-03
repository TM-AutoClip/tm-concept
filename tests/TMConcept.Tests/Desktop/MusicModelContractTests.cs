using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using TMConcept.Core.Models;
using TMConcept.Core.Music;
using TMConcept.Providers.Music;
using TMConcept.Speech.Music;
using TMConcept.Tests.Architecture;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// Music 1 (2 Dec 2026): every music model of the catalog, as the app's generators give it (<see cref="IAudioGenerator.Model"/>), keeps the
/// contract its screens and the pipeline rely on: unique keys a script reads as <c>--key</c>, a recommended value that is valid, a name and
/// a help text in both languages, abilities that agree with the catalog (words, a fixed length), and a local family's script takes every
/// setting the model declares. Nothing runs.
/// </summary>
public sealed partial class MusicModelContractTests
{
    private static readonly IReadOnlyDictionary<string, string> Turkish = Texts("tr");

    private static readonly IReadOnlyDictionary<string, string> English = Texts("en");

    [Fact]
    public void EveryMusicModelDeclaresItsSettingsAndAbilitiesWithTheirTexts()
    {
        using var app = new DesktopHarness();
        var generators = app.Services.GetServices<IAudioGenerator>().ToList();
        var music = app.Get<IModelCatalog>().All.Where(m => m.Capabilities.HasFlag(ModelCapability.Music)).ToList();
        var withSettings = 0;

        foreach (var entry in music)
        {
            var key = ModelBase.KeyOf(entry);
            var model = generators.Single(g => g.Handles(entry, AudioKind.Music)).Model(entry);
            model.Key.ShouldBe(key);
            model.Settings.Select(s => s.Key).Distinct(StringComparer.Ordinal).Count().ShouldBe(model.Settings.Count, key + ": unique keys");
            foreach (var setting in model.Settings)
            {
                SettingKey().IsMatch(setting.Key).ShouldBeTrue(key + ": " + setting.Key + " is a plain argument name");
                setting.Normalize(setting.Recommended).ShouldBe(setting.Recommended, key + ": " + setting.Key + "'s recommended value is valid");
                setting.Normalize(null).ShouldBe(setting.Recommended, key + ": a missing value is the recommended one");
                foreach (var text in new[] { setting.TextKey, setting.TextKey + ".tip" }.Concat(setting.Unit.Length > 0 ? [setting.Unit] : []))
                {
                    Turkish.ShouldContainKey(text, key);
                    English.ShouldContainKey(text, key);
                }

                foreach (var option in (setting as IChoiceMusicSetting)?.Options.Where(o => o.Translated) ?? [])
                {
                    Turkish.ShouldContainKey(option.Label, key);
                    English.ShouldContainKey(option.Label, key);
                }
            }

            var abilities = model.Abilities;
            abilities.MaxSeconds.ShouldBeGreaterThan(0, key);
            abilities.Lyrics.ShouldBe(entry.MusicLyrics, key + ": the lyrics field only for a model this version sends words to");
            abilities.LyricTags.ShouldAllBe(t => t.StartsWith('[') && t.EndsWith(']'), key);
            abilities.PromptLanguages.ShouldAllBe(l => l.Length == 2, key + ": ISO 639-1 codes");
            foreach (var language in abilities.PromptLanguages)
            {
                Turkish.ShouldContainKey("music.language." + language, key);
                English.ShouldContainKey("music.language." + language, key);
            }

            abilities.ShortestSeconds.ShouldBeInRange(1, abilities.MaxSeconds, key + ": the shortest is declared within the model's range");
            if (abilities.Length == MusicLengthKind.Fixed)
            {
                entry.MusicSeconds.ShouldBe(abilities.MaxSeconds, key + ": a fixed length is the catalog's length");
                abilities.ShortestSeconds.ShouldBe(abilities.MaxSeconds, key + ": a fixed-length model is asked its own length");
            }

            Turkish.ShouldContainKey("music.length." + abilities.Length.ToString().ToLowerInvariant(), key);
            withSettings += model.Settings.Count > 0 ? 1 : 0;
        }

        withSettings.ShouldBeGreaterThan(20, "AudioLDM 2, MusicGen, MAGNeT, DiffRhythm and ACE-Step declare their settings");
    }

    [Fact]
    public void TheDevelopersAudioLdm2LargeMakesTwentySecondsAtOnceAndUnderstandsEnglishOnly()
    {
        using var app = new DesktopHarness();
        var entry = app.Get<IModelCatalog>().Find(ModelProviders.Local, "audioldm2-large").ShouldNotBeNull();
        var model = app.Get<IMusicGenerators>().For(entry).ShouldNotBeNull().Model(entry);

        model.Abilities.MaxSeconds.ShouldBe(20);
        model.Abilities.Length.ShouldBe(MusicLengthKind.Asked);
        model.Abilities.NegativePrompt.ShouldBeTrue();
        model.Abilities.Understands("tr").ShouldBeFalse();
        model.Abilities.Understands("en").ShouldBeTrue();
        model.Settings.Select(s => (s.Key, s.Recommended)).ShouldBe([("steps", "50"), ("guidance", "3.5"), ("candidates", "1")]);
        var plan = app.Get<IMusicLengthPlanner>().Plan(model.Abilities, 60, sung: false);
        plan.Pieces.ShouldBe([17, 17, 17, 17], "60 s is no longer 20 s: four pieces joined");
        app.Get<IMusicProducer>().Estimate(entry, 60, sung: false).ShouldBe(new MusicEstimate(60, 0, true) { Pieces = 4, Joins = true });
    }

    [Fact]
    public void NoModelPromisesMoreAtOnceThanItsGeneratorMakes()
    {
        // Review of music 1: "Program composes" said 900 s at once while its composer cut to 600 s; the planner believed it and asked one piece.
        using var app = new DesktopHarness();
        var music = app.Get<IModelCatalog>().All.Where(m => m.Capabilities.HasFlag(ModelCapability.Music)).ToList();
        foreach (var generator in app.Services.GetServices<IAudioGenerator>())
        {
            foreach (var entry in music.Where(m => generator.Handles(m, AudioKind.Music)))
            {
                var limit = generator switch
                {
                    ILocalMusicFamilyGenerator family => family.Family.Variants.Single(v => v.Id == entry.Id).MaxSeconds,
                    ScoreMusicGenerator => ScoreRules.MaxSeconds,
                    ElevenLabsMusicGenerator => ElevenLabsMusicGenerator.MaxMs / 1000,
                    RakkaseMusicGenerator => RakkasePlanRules.MaxSeconds,
                    LyriaMusicGenerator => entry.MusicSeconds > 0 ? entry.MusicSeconds : MusicGenerationRules.SongSeconds,
                    _ => throw new InvalidOperationException(generator.GetType().Name + " is new: write its real longest piece here"),
                };
                var abilities = generator.Model(entry).Abilities;
                abilities.MaxSeconds.ShouldBeLessThanOrEqualTo(limit, ModelBase.KeyOf(entry));
                abilities.MaxSeconds.ShouldBeLessThanOrEqualTo(MusicGenerationRules.MaxSeconds, ModelBase.KeyOf(entry));
            }
        }

        var full = app.Get<IModelCatalog>().Find(ModelProviders.Local, DiffRhythmModels.Full12.Id).ShouldNotBeNull();
        app.Get<IMusicGenerators>().For(full).ShouldNotBeNull().Model(full).Abilities.ShortestSeconds
            .ShouldBe(DiffRhythmModels.FullShortestSeconds, "DiffRhythm 1.2 Full declares its own shortest");
    }

    [Fact]
    public void ACandidateSettingIsRankedWithoutLibrosa()
    {
        // Review of music 1: diffusers 0.32.2 ranks AudioLDM 2's candidates only with librosa, which the environment does not have; the
        // script ranks them itself (SciPy resampling, the pipeline's CLAP model), so "Candidates" picks the best one.
        using var app = new DesktopHarness();
        var catalog = app.Get<IModelCatalog>();
        var checkedFamilies = 0;
        foreach (var generator in app.Services.GetServices<IAudioGenerator>().OfType<ILocalMusicFamilyGenerator>())
        {
            var declares = generator.Family.Variants.Any(v => ((IAudioGenerator)generator).Model(catalog.Find(ModelProviders.Local, v.Id).ShouldNotBeNull(v.Id))
                .Settings.Any(s => s.Key == "candidates"));
            if (!declares)
            {
                continue;
            }

            var script = File.ReadAllText(Path.Combine(RepositoryFiles.Root, "src", "TMConcept.Speech", "Python", "Files", generator.Family.Script));
            var packages = generator.Family.Environment.Packages;
            var librosa = packages.Any(p => p.StartsWith("librosa", StringComparison.OrdinalIgnoreCase));
            var ownRanking = script.Contains("pipe.score_waveforms = ", StringComparison.Ordinal) && script.Contains("resample_poly", StringComparison.Ordinal)
                && packages.Any(p => p.StartsWith("scipy", StringComparison.OrdinalIgnoreCase));
            (librosa || ownRanking).ShouldBeTrue(generator.Family.Script + ": candidates are ranked (librosa in the environment, or the script's own ranking)");
            checkedFamilies++;
        }

        checkedFamilies.ShouldBe(1, "AudioLDM 2 declares the candidates");
    }

    [Fact]
    public void ALocalFamilysScriptTakesEverySettingItsModelsDeclare()
    {
        using var app = new DesktopHarness();
        var catalog = app.Get<IModelCatalog>();
        foreach (var generator in app.Services.GetServices<IAudioGenerator>().OfType<ILocalMusicFamilyGenerator>())
        {
            var script = File.ReadAllText(Path.Combine(RepositoryFiles.Root, "src", "TMConcept.Speech", "Python", "Files", generator.Family.Script));
            foreach (var variant in generator.Family.Variants)
            {
                var model = ((IAudioGenerator)generator).Model(catalog.Find(ModelProviders.Local, variant.Id).ShouldNotBeNull(variant.Id));
                foreach (var setting in model.Settings)
                {
                    script.ShouldContain("\"--" + setting.Key + "\"", Case.Sensitive, generator.Family.Script + " reads " + setting.Key);
                }
            }
        }
    }

    private static Dictionary<string, string> Texts(string language)
    {
        var file = Path.Combine(RepositoryFiles.Root, "src", "TMConcept.Desktop", "Lang", language + ".json");
        return JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(file)) ?? [];
    }

    [GeneratedRegex("^[a-z][a-z0-9-]*$")]
    private static partial Regex SettingKey();
}
