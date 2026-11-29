using TMConcept.Core.Engines;
using TMConcept.Core.Models;
using TMConcept.Desktop.Localization;

namespace TMConcept.Desktop.Components;

/// <summary>
/// A local model's licence that is not plainly commercial (non-commercial, or commercial only under conditions; 0.1.17), asked once per model
/// before its first download, the same way on every page. Not a danger question (0.1.18): the licence limits the use, the model runs.
/// </summary>
public sealed class ModelLicenseTerms(Localizer text) : ILicenseTerms
{
    /// <inheritdoc />
    public int Order => 1;

    /// <inheritdoc />
    public LicenseQuestion? For(CatalogModel? model, EngineKind? engine)
    {
        if (model is null || model.LicenseUse == LicenseUse.Commercial)
        {
            return null;
        }

        var key = ModelBase.KeyOf(model);
        var message = text.Format(model.LicenseUse == LicenseUse.NonCommercial ? "models.license.message.noncommercial" : "models.license.message.limited",
            model.Name, text["license." + model.License], text["license." + model.License + ".terms"], model.LicenseUrl);
        return new LicenseQuestion(key, text.Format("models.license.title", model.Name), message, "the license of " + key + " (" + model.License + ")");
    }
}
