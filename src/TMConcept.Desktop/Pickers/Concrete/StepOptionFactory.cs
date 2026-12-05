using System.Globalization;
using TMConcept.Core.Models;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Speech;
using TMConcept.Desktop.Catalog;
using TMConcept.Desktop.Components;
using TMConcept.Desktop.Localization;

namespace TMConcept.Desktop.Pickers;

/// <inheritdoc cref="IStepOptionFactory" />
/// <remarks>A model its provider retired (<see cref="IModelRetirement"/>, plan 0.1.95) is offered by no step.</remarks>
public sealed class StepOptionFactory(IModelOptionFactory looks, IModelNotes notes, ISpeechService speech, IComponentInstallFlow installs, IAppText text,
    IModelAccess access, IModelRetirement retirement)
    : StepOptionFactoryBase(looks, notes, access)
{
    /// <inheritdoc />
    protected override string Unreachable => " · " + text["models.unreachable"];

    /// <inheritdoc />
    public override bool Usable(PipelineStep step, CatalogModel model, string language)
    {
        ArgumentNullException.ThrowIfNull(step);
        ArgumentNullException.ThrowIfNull(model);
        return !retirement.IsRetired(model)
            && (step.Code == PipelineSteps.DocumentText || !model.IsLocalOcr)
            && (step.Capability != ModelCapability.Speech || speech.EngineOf(model) is { } engine && engine.Supports(language));
    }

    /// <inheritdoc />
    protected override string Label(CatalogModel model)
    {
        ArgumentNullException.ThrowIfNull(model);

        // What the label says per origin is one table (B10): free with its card class and install state, or the provider and its price.
        var look = ModelOriginLooks.Of(model.Origin);
        if (look.FreeKey is { } free)
        {
            return model.Name + " · " + text[free]
                + (look.ShowsCardClass && model.MinVideoMemoryGb > 0 ? " · " + text.Format("models.tier", model.MinVideoMemoryGb) : string.Empty)
                + (look.InstallPrefix is { } prefix && installs.Planner.Find(prefix + model.Id) is { Ready: false } ? " · " + text["models.not_installed"] : string.Empty);
        }

        var price = model.Capabilities.HasFlag(ModelCapability.Image)
            ? text.Usd(model.ImageUsd) + "/img"
            : model.Capabilities.HasFlag(ModelCapability.Speech)
                ? text.Usd(model.SpeechUsdPerMillionCharacters) + "/1M chr"
                : string.Create(CultureInfo.InvariantCulture, $"{model.InputUsd:0.##} / {model.OutputUsd:0.##} $");
        return model.Name + " · " + model.Provider + " · " + price;
    }
}
