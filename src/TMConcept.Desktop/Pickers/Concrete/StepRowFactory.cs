using Microsoft.Extensions.Logging;
using TMConcept.Core.Engines;
using TMConcept.Core.Models;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Profiles;
using TMConcept.Desktop.Catalog;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Pickers;

/// <inheritdoc cref="IStepRowFactory" />
public sealed class StepRowFactory(IModelCatalog catalog, IStepOptionFactory options, IModelListOrder order, IModelNotes notes,
    IEnumerable<IVideoEngine> engines, ISavedChoiceMatcher matcher, IStepChoiceCodec codec, IStepVoiceList voices, IAppText text,
    IContentLanguageProvider languages, ILogger<StepRowFactory> logger) : StepRowFactoryBase
{
    /// <summary>The "saved" mark of a row whose saved choice is not offered any more: never equal to a row's key, so it is saved again.</summary>
    private const string StaleChoice = "\u0000stale";

    private readonly IReadOnlyList<IVideoEngine> _engines = engines.OrderBy(e => e.Kind).ToList();

    /// <inheritdoc />
    protected override StepModelRowViewModel Card(PipelineStep step, string language)
    {
        // Only what this page offers: a voice that does not speak the profile's language is not recommended either.
        // The default voice of the profile's language is suggested first.
        var suggested = step.Code == PipelineSteps.Speech
            ? step.Recommended.OrderBy(r => r == languages.Of(language).VoiceModel ? 0 : 1).ToList()
            : step.Recommended;
        var recommended = suggested
            .Select(r => (Code: r, Model: catalog.All.FirstOrDefault(m => m.Provider + "/" + m.Id == r)))
            .Where(r => r.Model is null || options.Usable(step, r.Model, language))
            .ToList();
        return new StepModelRowViewModel(step, text["step." + step.Code], text["step." + step.Code + ".purpose"],
            text.Format("models.recommended", string.Join(" · ", recommended.Select(r => r.Model?.Name ?? r.Code))), text["models.effort.auto"],
            recommended.Select(r => r.Code).ToList());
    }

    /// <inheritdoc />
    protected override IEnumerable<StepOption> Options(PipelineStep step, string language, HardwareSnapshot hardware)
    {
        yield return new StepOption(StepOptionKind.None, null, step.Optional ? text["step." + step.Code + ".off"] : text["models.none"]);

        // The usual order (local, the app's Ollama, the user's servers, then the online providers by name), then the one order of every model
        // list (the developer, 18 Nov 2026 and 0.1.60): what runs here, online, what this card cannot run (red) always last.
        var models = catalog.With(step.Capability).Where(m => options.Usable(step, m, language))
            .OrderBy(m => m.Origin).ThenBy(m => m.Provider, StringComparer.Ordinal).ThenBy(m => m.Name, StringComparer.Ordinal)
            .Select(m => options.Option(m, hardware))
            .ToList();
        foreach (var option in order.Order(models, o => order.GroupOf(o.Model!, o.IsError)))
        {
            yield return option;
        }
    }

    /// <inheritdoc />
    protected override string ListTip(StepModelRowViewModel row, string language, HardwareSnapshot hardware) =>
        // Which entries share useful catalog facts (the profile's language, own voices, commercial use, this card).
        notes.ListTip(row.Options.Where(o => o.Model is not null).Select(o => (o.Model!, options.Facts(o.Model!, hardware))).ToList(), language);

    /// <inheritdoc />
    protected override IEnumerable<EngineOption> Engines() => _engines.Select(e => new EngineOption(e.Kind, e.Name + " · " + text[e.TagKey]));

    /// <inheritdoc />
    protected override void Show(StepModelRowViewModel row, StepModelChoice? saved, string language)
    {
        var chosen = StepModelResolver.Options(saved);
        row.Selected = matcher.Match(row, saved, language, out var stale);
        row.Effort = row.Efforts.FirstOrDefault(e => e.Value == chosen.Effort) ?? row.Efforts.FirstOrDefault();
        row.Engine = row.Engines.FirstOrDefault(e => e.Kind == chosen.Engine) ?? row.Engines.FirstOrDefault();
        row.Speed = (decimal)Math.Clamp(chosen.Speed, ProfileLimits.SpeedMin, ProfileLimits.SpeedMax);
        voices.Fill(row, chosen.Voice, language);
        if (!stale && row.IsVoiceStep && chosen.Voice.Length > 0 && row.Selected?.Model is not null && row.Voice is { } shown && shown.Value != chosen.Voice)
        {
            // The saved voice is not offered any more (a removed own voice): the first voice is shown, said and saved at the next prepare.
            logger.LogWarning("The saved voice of the narration is not offered any more; the first voice of the model is shown");
            row.Fallback = text.Format("speech.fallback.voice", shown.Label);
            stale = true;
        }

        // A saved model that is not offered now is shown as unavailable and counts as saved (it is kept). A voice replaced because it
        // does not speak the profile's language (said on the step) is not counted as saved, so the next prepare writes the shown voice
        // and a process never uses the old one. A shown voice that is not the saved one (none was saved yet: the model's first voice is
        // shown) is written at the next prepare too.
        row.Saved = stale || (row.IsVoiceStep && row.Selected?.Model is not null && (row.Voice?.Value ?? string.Empty) != chosen.Voice)
            ? StaleChoice
            : codec.Key(row);
    }
}
