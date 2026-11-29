using TMConcept.Core.Models;

namespace TMConcept.Desktop.Catalog;

/// <summary>
/// The one way every model list (the step pickers, the music page, the video page's music models) reads a model on this computer (S3, B9):
/// its fit (<see cref="IModelFit"/>) and licence badge as one look, and the catalog facts its notes are made of.
/// </summary>
public interface IModelOptionFactory
{
    /// <summary>The fit of <paramref name="model"/> on this computer (<see cref="ModelFitResult.None"/> when no fit handles it).</summary>
    ModelFitResult Fit(CatalogModel model, HardwareSnapshot hardware);

    /// <summary>The words after the entry's base label and its one colour.</summary>
    ModelLook Look(CatalogModel model, HardwareSnapshot hardware);

    /// <summary>What the code knows about <paramref name="model"/> besides its catalog entry (a voice's languages, the card it would run on…).</summary>
    ModelFacts Facts(CatalogModel model, HardwareSnapshot hardware);
}
