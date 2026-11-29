using TMConcept.Core.Hardware;
using TMConcept.Core.Models;
using TMConcept.Core.Speech;
using TMConcept.Desktop.Localization;

namespace TMConcept.Desktop.Catalog;

/// <summary>
/// A Python voice with a graphics card class (the same rule as the voice's note): no usable NVIDIA card → the processor (yellow); a card of a
/// lower class → red; its own class or lower → green; the card's memory unknown → yellow.
/// </summary>
public sealed class SpeechModelFit(Localizer text) : IModelFit
{
    /// <inheritdoc />
    public bool Handles(CatalogModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return model.Origin == ModelOrigin.Local && model.Capabilities.HasFlag(ModelCapability.Speech) && !model.Capabilities.HasFlag(ModelCapability.Image);
    }

    /// <inheritdoc />
    public ModelFitResult Evaluate(CatalogModel model, HardwareSnapshot hardware)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(hardware);
        if (model.MinVideoMemoryGb <= 0 || hardware.SpeechCards is not { } cards)
        {
            return ModelFitResult.None;
        }

        if (SpeechDevices.CudaCard(cards) is not { } card)
        {
            return new ModelFitResult(ModelFitVerdict.Warning, " · " + text["models.tier.processor"], null, NoCard: true);
        }

        if (card.VideoMemoryBytes is not { } bytes)
        {
            return new ModelFitResult(ModelFitVerdict.Warning);
        }

        return VramTiers.Sees(VramTiers.ForCard(bytes), VramTiers.ForModel(model.MinVideoMemoryGb))
            ? new ModelFitResult(ModelFitVerdict.Ok, string.Empty, bytes)
            : new ModelFitResult(ModelFitVerdict.Error, " · " + text["models.tier.too_big"], bytes);
    }
}
