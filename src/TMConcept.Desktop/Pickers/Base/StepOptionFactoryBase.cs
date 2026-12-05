using TMConcept.Core.Models;
using TMConcept.Core.Pipeline;
using TMConcept.Desktop.Catalog;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Pickers;

/// <summary>
/// The entry of a model (<see cref="IStepOptionFactory"/>): the look and the facts come from the one model look of the app
/// (<see cref="IModelOptionFactory"/>); a subclass writes the base label and says which models a step offers. A model a saved key cannot reach
/// (<see cref="IModelAccess"/>, plan 0.1.95) is grey with its reason.
/// </summary>
public abstract class StepOptionFactoryBase(IModelOptionFactory looks, IModelNotes notes, IModelAccess access) : IStepOptionFactory
{
    /// <inheritdoc />
    public abstract bool Usable(PipelineStep step, CatalogModel model, string language);

    /// <inheritdoc />
    public StepOption Option(CatalogModel model, HardwareSnapshot hardware)
    {
        ArgumentNullException.ThrowIfNull(model);
        var look = looks.Look(model, hardware);
        var unreachable = access.IsGreyed(model);
        return new StepOption(StepOptionKind.Model, model, Label(model) + look.Note + (unreachable ? Unreachable : string.Empty))
        {
            IsOk = look.IsOk && !unreachable, IsWarning = look.IsWarning && !unreachable, IsCaution = look.IsCaution && !unreachable,
            IsError = look.IsError && !unreachable, IsUnreachable = unreachable, Notes = notes.Text(model, Facts(model, hardware)),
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

    /// <summary>The words after the label of a model a saved key cannot reach.</summary>
    protected abstract string Unreachable { get; }
}
