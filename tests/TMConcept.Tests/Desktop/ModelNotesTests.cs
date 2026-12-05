using System.Text.RegularExpressions;
using Avalonia.Headless.XUnit;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using TMConcept.Core.Hardware;
using TMConcept.Core.Models;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Profiles;
using TMConcept.Core.Speech;
using TMConcept.Desktop.Catalog;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.ViewModels;
using TMConcept.Speech.Python;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// The "?" notes of the models (0.1.23): built only from the catalog and the engines' own facts (Turkish, licence, graphics card class, own
/// voices, size), never a judgement; a fact that is not known is left out.
/// </summary>
public sealed class ModelNotesTests
{
    /// <summary>The facts the app reads (0.1.88: the lookup is a service over the app's own models and the built-in image models).</summary>
    private static readonly IModelFactLookup Facts =
        new ModelFactLookup(AppModels.Advisor,
            new TMConcept.Engines.Images.LocalImageCatalog(new TMConcept.Engines.Images.LocalImageModels()));

    /// <summary>The app's terms classes (what a catalog entry's terms code means).</summary>
    private static readonly IModelTermsCatalog Terms = new ModelTermsCatalog([new NvidiaTrialModelTerms(), new GeminiFreeTierModelTerms()]);

    private static readonly string[] Judgements = ["best", "better", "recommended", "quality", "great", "en iyi", "daha iyi", "önerilen", "kalite", "harika"];

    [Fact]
    public void OnlyTheEnginesThatSpeakWithTheUsersSamplesSayTheyCopyAVoice()
    {
        // S3 (B9): the engines say it themselves; the notes no longer know Pocket TTS and Chatterbox by name.
        using var h = new DesktopHarness();
        var engines = h.Get<IEnumerable<ISpeechEngine>>().ToList();
        engines.Where(e => e.SpeaksOnlyWithSamples).Select(e => e.Code).ShouldBe([SpeechEngines.Pocket, SpeechEngines.Chatterbox], ignoreOrder: true);
        var chatterbox = engines.Single(e => e.Code == SpeechEngines.Chatterbox);
        var model = new CatalogModel { Provider = ModelProviders.Local, Id = SpeechEngines.Chatterbox, Name = "Chatterbox", Capabilities = ModelCapability.Speech };
        Facts.For(model, chatterbox, null, noCard: false).CopiesVoice.ShouldBe(true);
        Facts.For(model, new LanguageVoice([ContentLanguages.English]), null, noCard: false).CopiesVoice.ShouldBeNull();
    }

    [Fact]
    public void AVoiceSaysItsTurkishItsLicenceItsCardClassAndItsOwnVoices()
    {
        var text = Turkish();
        var notes = new ModelNotes(text, Terms);
        var xtts = new CatalogModel
        {
            Provider = ModelProviders.Local, Id = PythonVoices.XttsV2.Code, Name = "XTTS-v2", Capabilities = ModelCapability.Speech, MinVideoMemoryGb = 4,
            License = "cpml", LicenseUse = LicenseUse.NonCommercial,
        };
        var facts = Facts.For(xtts, new LanguageVoice([ContentLanguages.Turkish, ContentLanguages.English]), 8L << 30, noCard: false);

        var lines = notes.Lines(xtts, facts);

        lines.ShouldContain(text["notes.where.local"]);
        lines.ShouldContain(text["notes.turkish.yes"]);
        lines.ShouldContain(text.Format("notes.license.noncommercial", text["license.cpml"]));
        lines.ShouldContain(text.Format("notes.card.class", 4));
        lines.ShouldContain(text.Format("notes.card.fits", "8"));
        lines.ShouldContain(text["notes.voice.own"], "the XTTS-v2 catalog says it speaks with the user's own samples");
        facts.DownloadBytes.ShouldBe(PythonVoices.XttsV2.Files.Sum(f => f.ApproximateBytes));
        lines.ShouldNotContain(l => l.StartsWith(text.Format("notes.price.speech", string.Empty), StringComparison.Ordinal), "a local voice has no price");
    }

    [Fact]
    public void AVoiceWithoutTurkishSaysSoAndATooSmallCardIsNamed()
    {
        var text = Turkish();
        var model = new CatalogModel
        {
            Provider = ModelProviders.Local, Id = "some-voice", Name = "Some voice", Capabilities = ModelCapability.Speech, MinVideoMemoryGb = 12,
            License = "apache-2.0",
        };
        var lines = new ModelNotes(text, Terms).Lines(model, Facts.For(model, new LanguageVoice([ContentLanguages.English]), 6L << 30, noCard: false));

        lines.ShouldContain(text["notes.turkish.no"]);
        lines.ShouldContain(text.Format("notes.license.commercial", text["license.apache-2.0"]));
        lines.ShouldContain(text.Format("notes.card.too_big", "6"));
        lines.ShouldNotContain(text["notes.voice.own"], "the catalog says nothing about own voices for it: left out");
        lines.ShouldNotContain(text["notes.voice.builtin"]);
    }

    [Fact]
    public void AFreeTierModelWhoseTermsAreAlsoPaidSaysWhichKeyPaysAndATrialModelDoesNot()
    {
        // Plan 0.1.98: the Gemini API's free tier is the same model a billed key pays the catalog price for; NVIDIA's trial is only free.
        var text = Turkish();
        var gemini = new CatalogModel
        {
            Provider = "google", Id = "gemini-x", Name = "Gemini X", Capabilities = ModelCapability.Chat, InputUsd = 0.3m, OutputUsd = 2.5m,
            FreeTier = true, Terms = GeminiFreeTierModelTerms.TermsCode,
        };
        var trial = new CatalogModel
        {
            Provider = "nvidia", Id = "trial-x", Name = "Trial X", Capabilities = ModelCapability.Chat, FreeTier = true, Terms = NvidiaTrialModelTerms.TermsCode,
        };

        var geminiLines = new ModelNotes(text, Terms).Lines(gemini, ModelFacts.None);
        var trialLines = new ModelNotes(text, Terms).Lines(trial, ModelFacts.None);

        geminiLines.ShouldContain(text["notes.free_tier"]);
        geminiLines.ShouldContain(text["notes.free_tier.also_paid"]);
        geminiLines.ShouldContain(text.Format("notes.price.text", text.Usd(0.3m), text.Usd(2.5m)), "the price a billed key pays is shown");
        trialLines.ShouldContain(text["notes.free_tier"]);
        trialLines.ShouldNotContain(text["notes.free_tier.also_paid"], "a trial model is only free");
    }

    [Fact]
    public void AnUnknownFactIsLeftOutNeverGuessed()
    {
        var text = new Localizer(Microsoft.Extensions.Logging.Abstractions.NullLogger<Localizer>.Instance);
        var online = new CatalogModel { Provider = "openai", Id = "gpt-x", Name = "GPT X", Capabilities = ModelCapability.Chat, InputUsd = 1.25m, OutputUsd = 10m };

        var lines = new ModelNotes(text, Terms).Lines(online, ModelFacts.None);

        lines.ShouldBe([text.Format("notes.where.online", "openai"), text.Format("notes.price.text", text.Usd(1.25m), text.Usd(10m))]);
    }

    [Fact]
    public void EveryCatalogModelGetsOnlyFactLinesAndNoJudgement()
    {
        using var h = new DesktopHarness();
        foreach (var language in new[] { "en", "tr" })
        {
            var text = new Localizer(Microsoft.Extensions.Logging.Abstractions.NullLogger<Localizer>.Instance);
            text.Use(language);
            var notes = new ModelNotes(text, Terms);
            var templates = Localizer.Keys("en").Where(k => k.StartsWith("notes.", StringComparison.Ordinal) && !k.StartsWith("notes.tip.", StringComparison.Ordinal))
                .Select(k => Template(text[k])).ToList();
            var models = h.Get<IModelCatalog>().All;
            models.Count.ShouldBeGreaterThan(10);
            foreach (var model in models)
            {
                var engine = h.Get<ISpeechService>().EngineOf(model);
                var lines = notes.Lines(model, Facts.For(model, model.Capabilities.HasFlag(ModelCapability.Speech) ? engine : null, 8L << 30, false));
                lines.ShouldNotBeEmpty();
                foreach (var line in lines)
                {
                    templates.Any(t => t.IsMatch(line)).ShouldBeTrue($"{model.Provider}/{model.Id}: '{line}' is not a catalog fact line");
                    Judgements.Any(j => Regex.IsMatch(line, @"\b" + j + @"\b", RegexOptions.IgnoreCase)).ShouldBeFalse($"{model.Id}: '{line}'");
                }
            }
        }
    }

    [Fact]
    public void TheListTipNamesTheEntriesThatShareUsefulFacts()
    {
        var text = Turkish();
        var voice = new LanguageVoice([ContentLanguages.Turkish]);
        CatalogModel Model(string id, string license, LicenseUse use, int card) => new()
        {
            Provider = ModelProviders.Local, Id = id, Name = id, Capabilities = ModelCapability.Speech, License = license, LicenseUse = use, MinVideoMemoryGb = card,
        };
        var copies = Model(PythonVoices.XttsV2.Code, "cpml", LicenseUse.NonCommercial, 4);
        var open = Model(PythonVoices.Trendyol.Code, "mit", LicenseUse.Commercial, 8);
        var big = Model("big", "apache-2.0", LicenseUse.Commercial, 24);
        var entries = new[] { copies, open, big }.Select(m => (m, Facts.For(m, voice, 8L << 30, false))).ToList();

        var tip = new ModelNotes(text, Terms).ListTip(entries, ContentLanguages.Turkish).Split('\n');

        tip.ShouldContain(text.Format("notes.tip.own_voice", copies.Name));
        tip.ShouldContain(text.Format("notes.tip.commercial", open.Name + ", " + big.Name));
        tip.ShouldContain(text.Format("notes.tip.all.language", "Türkçe", open.Name), "Turkish, commercial use and an 8 GB card: only the MIT voice of the 8 GB class");
        new ModelNotes(text, Terms).ListTip([], ContentLanguages.Turkish).ShouldBeEmpty();
    }

    [Fact]
    public void TheTurkishVoiceTipNamesChatterboxForOwnVoicesAndAProcessorVoiceForCommercialUseHere()
    {
        using var h = new DesktopHarness();
        var text = Turkish();
        var speech = h.Get<ISpeechService>();
        var voices = h.Get<IModelCatalog>().All.Where(m => m.Provider == ModelProviders.Local && m.Capabilities.HasFlag(ModelCapability.Speech)).ToList();
        var entries = voices.Select(m => (m, Facts.For(m, speech.EngineOf(m), 6L << 30, false))).ToList();
        var chatterbox = voices.Single(m => m.Id == SpeechEngines.Chatterbox);
        var cep = voices.Single(m => m.Id == SpeechEngines.AhenkCep);

        var tip = new ModelNotes(text, Terms).ListTip(entries, ContentLanguages.Turkish).Split('\n');

        tip.Single(l => l.StartsWith(text.Format("notes.tip.own_voice", string.Empty), StringComparison.Ordinal)).ShouldContain(chatterbox.Name,
            Case.Sensitive, "Chatterbox speaks only with the user's own samples");
        tip.Single(l => l.StartsWith(text.Format("notes.tip.all.language", "Türkçe", string.Empty), StringComparison.Ordinal)).ShouldContain(cep.Name,
            Case.Sensitive, "Ahenk Cep is Turkish, CC BY and needs no card: it runs on this computer");
        new ModelNotes(text, Terms).Lines(chatterbox, entries.Single(e => e.m == chatterbox).Item2).ShouldContain(text["notes.voice.own"]);
        new ModelNotes(text, Terms).Lines(cep, entries.Single(e => e.m == cep).Item2).ShouldContain(text["notes.license.credit"], "CC BY asks for credit");
        new ModelNotes(text, Terms).Lines(cep, entries.Single(e => e.m == cep).Item2)
            .ShouldContain(text.Format("notes.license.commercial", text["license.cc-by-4.0"]));
    }

    [Fact]
    public void AServerModelIsNotCalledFreeAndAnOnlineOneNamesItsProvider()
    {
        var text = new Localizer(Microsoft.Extensions.Logging.Abstractions.NullLogger<Localizer>.Instance);
        var notes = new ModelNotes(text, Terms);
        var server = new CatalogModel { Provider = TMConcept.Core.Endpoints.EndpointCodes.For(Guid.NewGuid()), Id = "m", Name = "M · box", Capabilities = ModelCapability.Chat };
        var local = new CatalogModel { Provider = ModelProviders.Local, Id = "l", Name = "L", Capabilities = ModelCapability.Speech };
        var online = new CatalogModel { Provider = "zai", Id = "glm", Name = "GLM", Capabilities = ModelCapability.Chat, InputUsd = 1m, OutputUsd = 2m };

        notes.Lines(server, ModelFacts.None)[0].ShouldBe(text["notes.where.endpoint"]);
        notes.ListTip([(server, ModelFacts.None), (local, ModelFacts.None)], ContentLanguages.English).Split('\n')
            .ShouldContain(text.Format("notes.tip.free", local.Name), "only local models are free; a server has no recorded price");
        notes.Lines(online, Facts.For(online, null, null, false, providerName: "Z.ai"))[0].ShouldBe(text.Format("notes.where.online", "Z.ai"));
    }

    [Fact]
    public void TheLongContextPriceIsNamedNextToTheShortOne()
    {
        var text = new Localizer(Microsoft.Extensions.Logging.Abstractions.NullLogger<Localizer>.Instance);
        var model = new CatalogModel
        {
            Provider = "anthropic", Id = "h", Name = "H", Capabilities = ModelCapability.Chat, InputUsd = 0.10m, OutputUsd = 0.50m,
            LongContextTokens = 100_000, LongInputUsd = 0.50m, LongOutputUsd = 2.50m, ContextTokens = 1_000_000,
        };

        new ModelNotes(text, Terms).Lines(model, ModelFacts.None).ShouldContain(text.Format("notes.price.long", 100_000.ToString("N0", text.Culture), text.Usd(0.50m), text.Usd(2.50m)));
    }

    [Fact]
    public void ProcessorChosenUnderImageAccelerationIsNotCalledNoCard()
    {
        var text = new Localizer(Microsoft.Extensions.Logging.Abstractions.NullLogger<Localizer>.Instance);
        var model = new CatalogModel { Provider = ModelProviders.Local, Id = "img", Name = "Img", Capabilities = ModelCapability.Image, MinVideoMemoryGb = 6 };

        var chosen = new ModelNotes(text, Terms).Lines(model, Facts.For(model, null, null, noCard: false, processorChosen: true));
        var none = new ModelNotes(text, Terms).Lines(model, Facts.For(model, null, null, noCard: true));

        chosen.ShouldContain(text["notes.card.processor_chosen"]);
        chosen.ShouldNotContain(text["notes.card.processor"]);
        none.ShouldContain(text["notes.card.processor"]);
    }

    [Fact]
    public void AnAppOllamaModelSaysItsContextImagesAndThinking()
    {
        var text = new Localizer(Microsoft.Extensions.Logging.Abstractions.NullLogger<Localizer>.Instance);
        var model = TMConcept.Core.AppOllama.AppModelCatalog.Models.First(m => m.Vision);

        var notes = new ModelNotes(text, Terms).Text(model).Split('\n');

        notes.ShouldContain(text["notes.vision"]);
        notes.ShouldContain(text[model.CanThink ? "notes.thinks" : "notes.thinks.no"]);
        notes.ShouldContain(text.Format("notes.context", model.ContextTokens.ToString("N0", text.Culture)));
    }

    [AvaloniaFact]
    public async Task ThePickersShowTheNotesOfEveryModelAndAListTip()
    {
        using var h = new DesktopHarness(s => s.AddSingleton<IGpuInfo>(new FakeGpu(8L << 30)));
        await FirstRunTests.CreateAsync(h);
        var text = h.Get<IAppText>();
        var picker = h.Get<StepPickerViewModel>();
        await picker.LoadAsync(null, ContentLanguages.Turkish, [PipelineSteps.Images, PipelineSteps.Speech]);

        foreach (var row in picker.Rows)
        {
            row.Options.Where(o => o.Model is not null).ShouldAllBe(o => o.Notes.Length > 0);
            row.Options.Where(o => o.Model is null).ShouldAllBe(o => o.Notes.Length == 0);
            row.ListTip.ShouldNotBeEmpty(row.Step.Code);
        }

        var speech = picker.Row(PipelineSteps.Speech)!;
        speech.Options.Where(o => o.Model is not null).ShouldAllBe(o => o.Notes.Contains(text["notes.turkish.yes"]), "every voice offered for a Turkish profile speaks Turkish");
        speech.ListTip.ShouldContain(text.Format("notes.tip.speaks", OutputLanguages.NameIn(ContentLanguages.Turkish, text.Language), string.Empty).Trim());
        var images = picker.Row(PipelineSteps.Images)!;
        images.Options.Where(o => o.Model is { Provider: ModelProviders.Local, MinVideoMemoryGb: > 0 }).ShouldAllBe(o => o.Notes.Contains(text.Format("notes.card.class", o.Model!.MinVideoMemoryGb)));
    }

    [Fact]
    public void EveryOriginHasOneRowOfWhatTheListsSayAndItsKeysExist()
    {
        // 0.1.65 (B10): the label, the "where it runs" line and the unavailable reason come from one table, never an if-chain on the origin.
        var text = Turkish();
        foreach (var origin in Enum.GetValues<ModelOrigin>())
        {
            var look = ModelOriginLooks.Of(origin);
            text.Has(look.WhereKey).ShouldBeTrue(origin.ToString());
            (look.FreeKey is null || text.Has(look.FreeKey)).ShouldBeTrue(origin.ToString());
            (look.UnavailableKey is null || text.Has(look.UnavailableKey)).ShouldBeTrue(origin.ToString());
        }

        ModelOriginLooks.Of(ModelOrigin.Online).FreeKey.ShouldBeNull("a paid provider shows its price");
        new[] { ModelOrigin.Local, ModelOrigin.AppOllama, ModelOrigin.Endpoint }.ShouldAllBe(o => ModelOriginLooks.Of(o).FreeKey != null, "what runs here is free");
        var server = new CatalogModel { Provider = "endpoint:" + Guid.NewGuid().ToString("N"), Id = "m", Name = "M · Sunucum", Capabilities = ModelCapability.Chat };
        new ModelNotes(text, Terms).Lines(server, ModelFacts.None).ShouldContain(text["notes.where.endpoint"]);
    }

    private static IAppText Turkish()
    {
        var text = new Localizer(Microsoft.Extensions.Logging.Abstractions.NullLogger<Localizer>.Instance);
        text.Use("tr");
        return text;
    }

    /// <summary>A line template ("Licence {0}: commercial use allowed") as a pattern: the placeholders match anything.</summary>
    private static Regex Template(string template) =>
        new("^" + string.Join(".+", Regex.Split(template, @"\{\d\}").Select(Regex.Escape)) + "$", RegexOptions.Singleline);
}
