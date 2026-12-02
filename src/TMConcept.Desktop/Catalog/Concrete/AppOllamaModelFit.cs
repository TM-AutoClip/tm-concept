using TMConcept.Core.AppOllama;
using TMConcept.Core.Models;
using TMConcept.Desktop.Localization;

namespace TMConcept.Desktop.Catalog;

/// <summary>
/// A model of the app's own Ollama copy, the same estimate as Settings → Local AI: weights and context on the card (green), larger than the
/// card (red: Ollama puts the rest in main memory, much slower), no card it can use (yellow: the processor).
/// </summary>
public sealed class AppOllamaModelFit(IAppText text, IAppModelAdvisor advisor) : IModelFit
{
    /// <inheritdoc />
    public bool Handles(CatalogModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return model.Origin == ModelOrigin.AppOllama;
    }

    /// <inheritdoc />
    public ModelFitResult Evaluate(CatalogModel model, HardwareSnapshot hardware)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(hardware);
        if (hardware.AppCards is not { } report)
        {
            return ModelFitResult.None;
        }

        var info = advisor.Find(model.Id) ?? advisor.Unknown(model.Id, (long)model.MemoryGb * 1024 * 1024 * 1024);
        var bytes = AppOllamaModelSource.OnCard(report) ? report.Largest()?.VideoMemoryBytes : null;
        return advisor.Fit(info, bytes) switch
        {
            AppModelFit.Fits => new ModelFitResult(ModelFitVerdict.Ok),
            AppModelFit.TooLarge => new ModelFitResult(ModelFitVerdict.Error, " · " + text["models.fit.too_large"]),
            _ => new ModelFitResult(ModelFitVerdict.Warning, " · " + text["models.tier.processor"]),
        };
    }
}
