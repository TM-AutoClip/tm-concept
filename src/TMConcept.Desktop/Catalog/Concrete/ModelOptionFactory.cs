using TMConcept.Core.Models;
using TMConcept.Core.Speech;
using TMConcept.Desktop.Dialogs;
using TMConcept.Desktop.Localization;

namespace TMConcept.Desktop.Catalog;

/// <inheritdoc cref="IModelOptionFactory" />
public sealed class ModelOptionFactory(IEnumerable<IModelFit> fits, ISpeechService speech, IApiKeyDialog keyDialog, Localizer text,
    Engines.Images.ILocalImageCatalog images) : IModelOptionFactory
{
    private readonly IReadOnlyList<IModelFit> _fits = fits.ToList();

    /// <inheritdoc />
    public ModelFitResult Fit(CatalogModel model, HardwareSnapshot hardware)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(hardware);
        return _fits.FirstOrDefault(f => f.Handles(model))?.Evaluate(model, hardware) ?? ModelFitResult.None;
    }

    /// <inheritdoc />
    public ModelLook Look(CatalogModel model, HardwareSnapshot hardware)
    {
        var fit = Fit(model, hardware);
        var note = fit.Note;
        bool warning = fit.Verdict == ModelFitVerdict.Warning, caution = false, error = fit.Verdict == ModelFitVerdict.Error;

        // The licence badge (0.1.18: red only means "cannot run on this card"): a licence with conditions yellow, a non-commercial one orange.
        switch (model.LicenseUse)
        {
            case LicenseUse.NonCommercial:
                note += " · " + text["models.license.badge.noncommercial"];
                caution = true;
                break;
            case LicenseUse.Limited:
                note += " · " + text["models.license.badge.limited"];
                warning = true;
                break;
        }

        // One colour: red wins over orange, orange over yellow, yellow over green.
        return new ModelLook(note, fit.Verdict == ModelFitVerdict.Ok && !warning && !caution && !error, warning && !caution && !error, caution && !error,
            error, fit);
    }

    /// <inheritdoc />
    public ModelFacts Facts(CatalogModel model, HardwareSnapshot hardware)
    {
        ArgumentNullException.ThrowIfNull(model);
        var voice = model.Capabilities.HasFlag(ModelCapability.Speech) ? speech.EngineOf(model) : null;
        var fit = Fit(model, hardware);
        var provider = model.RunsHere ? null : keyDialog.ProviderName(model.Provider);
        return ModelFactLookup.For(model, voice, fit.Card, fit.NoCard, fit.ProcessorChosen, provider, images);
    }
}
