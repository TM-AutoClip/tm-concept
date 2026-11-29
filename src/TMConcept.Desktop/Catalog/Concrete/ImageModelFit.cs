using TMConcept.Core.Hardware;
using TMConcept.Core.Models;
using TMConcept.Desktop.Localization;

namespace TMConcept.Desktop.Catalog;

/// <summary>
/// A local image model with a graphics card class: green when the image build's card sees its class (its own class and every lower one), red
/// with "this card cannot run it" above, yellow when the processor build runs it or the card's memory is unknown.
/// </summary>
public sealed class ImageModelFit(Localizer text) : IModelFit
{
    /// <inheritdoc />
    public bool Handles(CatalogModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return model.Origin == ModelOrigin.Local && model.Capabilities.HasFlag(ModelCapability.Image);
    }

    /// <inheritdoc />
    public ModelFitResult Evaluate(CatalogModel model, HardwareSnapshot hardware)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(hardware);

        // The card it would run on (the catalog facts): the processor build is chosen by the user under Image acceleration (a card may be
        // there), or there is no card it can use.
        var images = hardware.Images;
        var processorChosen = images is { Backend: ImageBackend.Cpu, Setting: ImageAcceleration.Cpu };
        var noCard = images is { Backend: ImageBackend.Cpu } && !processorChosen;
        var card = images is null || images.Backend == ImageBackend.Cpu ? null : images.Device?.VideoMemoryBytes;
        if (model.MinVideoMemoryGb <= 0)
        {
            return new ModelFitResult(ModelFitVerdict.None, string.Empty, card, noCard, processorChosen);
        }

        if (images is { Backend: not ImageBackend.Cpu, Device.VideoMemoryBytes: { } bytes } && bytes > 0)
        {
            return VramTiers.Sees(VramTiers.ForCard(bytes), VramTiers.ForModel(model.MinVideoMemoryGb))
                ? new ModelFitResult(ModelFitVerdict.Ok, string.Empty, card, noCard, processorChosen)
                : new ModelFitResult(ModelFitVerdict.Error, " · " + text["models.tier.too_big"], card, noCard, processorChosen);
        }

        return new ModelFitResult(ModelFitVerdict.Warning, string.Empty, card, noCard, processorChosen);
    }
}
