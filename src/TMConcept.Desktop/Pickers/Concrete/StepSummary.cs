using TMConcept.Core.Engines;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Pickers;

/// <inheritdoc cref="IStepSummary" />
public sealed class StepSummary(IEnumerable<IVideoEngine> engines, IAppText text) : StepSummaryBase
{
    private readonly IReadOnlyList<IVideoEngine> _engines = engines.ToList();

    /// <summary>
    /// A card's parts: "{short label}: {model}{ (effort)}", "off" for an optional step without a model, then the engine of the code step as a
    /// part of its own; the narration step names its voice after the model.
    /// </summary>
    protected override IEnumerable<string> Parts(StepModelRowViewModel row)
    {
        var label = text["steps.short." + row.Step.Code];
        var model = row.Selected switch
        {
            { Kind: StepOptionKind.Unavailable } option => option.Label,
            { Model: { } m } => m.Name + (row.HasEfforts && row.Effort is { Value.Length: > 0 } effort ? " (" + effort.Label + ")" : string.Empty),
            _ => text[row.Step.Optional ? "steps.off" : "steps.none"],
        };
        if (row.ShowVoice && row.Voice is { } voice)
        {
            model += " " + voice.Label;
        }

        yield return label + ": " + model;
        if (row.IsEngineStep && _engines.FirstOrDefault(e => e.Kind == row.Engine?.Kind) is { } engine)
        {
            yield return text["steps.short.engine"] + ": " + engine.Name;
        }
    }
}
