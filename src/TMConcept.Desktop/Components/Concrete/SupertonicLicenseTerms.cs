using TMConcept.Core.Engines;
using TMConcept.Core.Models;
using TMConcept.Core.Settings;
using TMConcept.Core.Speech;
using TMConcept.Desktop.Localization;

namespace TMConcept.Desktop.Components;

/// <summary>The use restrictions of the Supertonic 3 voice (OpenRAIL-M; its licence is otherwise commercial), before its first use.</summary>
public sealed class SupertonicLicenseTerms(Localizer text) : ILicenseTerms
{
    /// <inheritdoc />
    public int Order => 2;

    /// <inheritdoc />
    public LicenseQuestion? For(CatalogModel? model, EngineKind? engine) =>
        model is { Origin: ModelOrigin.Local, Id: SpeechEngines.Supertonic }
            ? new LicenseQuestion(LicenseTermKeys.Supertonic, text["speech.supertonic.license.title"], text["speech.supertonic.license.message"],
                "the Supertonic 3 terms")
            : null;
}
