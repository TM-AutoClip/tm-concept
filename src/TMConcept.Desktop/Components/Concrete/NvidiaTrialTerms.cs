using TMConcept.Core.Engines;
using TMConcept.Core.Models;
using TMConcept.Core.Settings;
using TMConcept.Desktop.Localization;

namespace TMConcept.Desktop.Components;

/// <summary>
/// NVIDIA's API trial terms (plan 0.1.96), asked once before the first model under them runs: trial and personal evaluation only, no
/// production use; inputs may be used to improve NVIDIA's models; no photo of a person or a face; a model may go away without notice; 40
/// requests a minute. Chosen by the model's catalog terms code (<see cref="NvidiaTrialModelTerms.TermsCode"/>, from <c>Catalogs/nvidia.json</c>
/// and its template for listed models), never by the provider's name. What the terms mean for person photos is
/// <see cref="NvidiaTrialModelTerms"/>'s.
/// </summary>
public sealed class NvidiaTrialTerms(IAppText text) : ILicenseTerms
{
    /// <inheritdoc />
    public int Order => 3;

    /// <inheritdoc />
    public LicenseQuestion? For(CatalogModel? model, EngineKind? engine) =>
        model is not null && string.Equals(model.Terms, NvidiaTrialModelTerms.TermsCode, StringComparison.Ordinal)
            ? new LicenseQuestion(LicenseTermKeys.Nvidia, text["nvidia.terms.title"], text["nvidia.terms.message"], "the NVIDIA API trial terms")
            : null;
}
