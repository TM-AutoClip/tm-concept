using TMConcept.Core.Models;
using TMConcept.Core.Pipeline;
using TMConcept.Desktop.Catalog;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Pickers;

/// <summary>
/// The entries of a step's picker (0.1.88, big classes 1: a part of <see cref="StepPickerViewModel"/>): which models a step offers in the
/// profile's language, each model's entry with its base label and the one look of every model list (<see cref="IModelOptionFactory"/>, which
/// asks the <see cref="IModelFit"/> of its kind), and the catalog facts its notes are made of.
/// </summary>
public interface IStepOptionFactory
{
    /// <summary>Whether <paramref name="step"/> offers <paramref name="model"/> for content in <paramref name="language"/>.</summary>
    bool Usable(PipelineStep step, CatalogModel model, string language);

    /// <summary>A model's entry: its label, its fit and licence colour, its notes.</summary>
    StepOption Option(CatalogModel model, HardwareSnapshot hardware);

    /// <summary>What the code knows about <paramref name="model"/> besides its catalog entry, with the card a page load looked at.</summary>
    ModelFacts Facts(CatalogModel model, HardwareSnapshot hardware);

    /// <summary>
    /// The card's memory when <paramref name="model"/> is a local image model of a higher graphics card class than the card the image build
    /// runs on (it cannot run here; never downloaded); null when it can, the build is the processor's, or the card's memory is unknown.
    /// </summary>
    long? TooBig(CatalogModel model, HardwareSnapshot hardware);
}
