using TMConcept.Core.Models;
using TMConcept.Core.Music;
using TMConcept.Desktop.Localization;

namespace TMConcept.Desktop.Catalog;

/// <summary>
/// A local music model that needs a graphics card (28 Nov 2026: its card class like every other local model): red when this computer cannot
/// run it (a card of a lower class, or no NVIDIA card: <see cref="LocalMusicCard.CannotRun"/>), yellow "tight" when its class is exactly the
/// card's class (0.1.60, K13), green otherwise; the entry names its class, "this card cannot run it", "tight", "NVIDIA only", "not verified on Linux".
/// </summary>
public sealed class MusicModelFit(Localizer text) : IModelFit
{
    /// <inheritdoc />
    public bool Handles(CatalogModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return model.Capabilities.HasFlag(ModelCapability.Music) && LocalMusicSupport.NeedsCard(model);
    }

    /// <inheritdoc />
    public ModelFitResult Evaluate(CatalogModel model, HardwareSnapshot hardware)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(hardware);
        if (hardware.Music is not { } card)
        {
            return ModelFitResult.None;
        }

        var note = " · " + text.Format("models.tier", model.MinVideoMemoryGb)
            + (card.TooBig(model) ? " · " + text["models.tier.too_big"] : string.Empty)
            + (card.Tight(model) ? " · " + text["models.tier.tight"] : string.Empty)
            + (card.NvidiaOnly ? " " + text["style.music.generatelocal.nvidia_only"] : string.Empty)
            + (card.Linux ? " " + text["style.music.generatelocal.unverified"] : string.Empty);
        var verdict = card.CannotRun(model) ? ModelFitVerdict.Error : card.Tight(model) ? ModelFitVerdict.Warning : ModelFitVerdict.Ok;
        return new ModelFitResult(verdict, note);
    }
}
