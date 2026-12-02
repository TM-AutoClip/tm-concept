using TMConcept.Core.Models;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// A music model in any music model list (the music page, the video page's music choice; S3: one record, before two): its catalog key
/// "provider/id", its label (price or install state, card class), the model, whether it is installed, its group of
/// <see cref="IModelListOrder"/>; red when this computer cannot run it (the card's class is too low or it needs an NVIDIA card that
/// is not there), orange when its licence is non-commercial (28 Nov 2026), yellow (<see cref="IsTight"/>) only when it is tight (its class is the card's class, 0.1.60, K13): a licence with conditions
/// gets the badge's words, not the yellow (the step pickers' yellow covers both).
/// </summary>
public sealed record MusicModelOption(string Key, string Label, CatalogModel Model, bool Ready, ModelListGroup Group,
    bool IsCaution = false, bool IsTight = false) : IMusicModelOption
{
    /// <summary>Red: this computer cannot run it (listed last, still offered: rule 19).</summary>
    public bool IsError => Group == ModelListGroup.CannotRun;

    /// <summary>A model this app installs and runs itself (not an online one).</summary>
    public bool Local => Model.Origin == ModelOrigin.Local;
}
