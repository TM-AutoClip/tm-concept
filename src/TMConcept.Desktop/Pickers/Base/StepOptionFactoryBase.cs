using TMConcept.Core.Models;
using TMConcept.Core.Pipeline;
using TMConcept.Desktop.Catalog;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Pickers;

/// <summary>
/// The entry of a model (<see cref="IStepOptionFactory"/>): the look and the facts come from the one model look of the app
/// (<see cref="IModelOptionFactory"/>); a subclass writes the base label and says which models a step offers.
/// </summary>
public abstract class StepOptionFactoryBase(IModelOptionFactory looks, IModelNotes notes) : IStepOptionFactory
{
    /// <inheritdoc />
    public abstract bool Usable(PipelineStep step, CatalogModel model, string language);

    /// <inheritdoc />
    public StepOption Option(CatalogModel model, HardwareSnapshot hardware)
    {
        ArgumentNullException.ThrowIfNull(model);
        var look = looks.Look(model, hardware);
        return new StepOption(StepOptionKind.Model, model, Label(model) + look.Note)
        {
            IsOk = look.IsOk, IsWarning = look.IsWarning, IsCaution = look.IsCaution, IsError = look.IsError,
            Notes = notes.Text(model, Facts(model, hardware)),
        };
    }

    /// <inheritdoc />
    public ModelFacts Facts(CatalogModel model, HardwareSnapshot hardware) => looks.Facts(model, hardware);

    /// <inheritdoc />
    public long? TooBig(CatalogModel model, HardwareSnapshot hardware)
    {
        ArgumentNullException.ThrowIfNull(model);
        return model.Capabilities.HasFlag(ModelCapability.Image) && looks.Fit(model, hardware) is { Verdict: ModelFitVerdict.Error, Card: { } card } ? card : null;
    }

    /// <summary>The entry's base label (before its look's words): the name with what it costs or where it runs.</summary>
    protected abstract string Label(CatalogModel model);
}
