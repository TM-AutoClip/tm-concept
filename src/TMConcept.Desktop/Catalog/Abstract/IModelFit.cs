using TMConcept.Core.Models;

namespace TMConcept.Desktop.Catalog;

/// <summary>
/// "How well does this model run here" for one kind of model (S3, 28 Nov 2026, B9 of the code layout report: before, an if chain in the step
/// pickers and a copy of its own in the music lists): local image models, Python voices, the app's Ollama models, local music models. One class
/// per kind from DI; <see cref="IModelOptionFactory"/> asks the one that handles a model. A new kind of model = a new class, not a new branch.
/// </summary>
public interface IModelFit
{
    /// <summary>Whether this fit speaks for <paramref name="model"/> (at most one fit handles a model).</summary>
    bool Handles(CatalogModel model);

    /// <summary>The verdict for <paramref name="model"/> on the computer <paramref name="hardware"/> describes.</summary>
    ModelFitResult Evaluate(CatalogModel model, HardwareSnapshot hardware);
}
