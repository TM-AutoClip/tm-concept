using TMConcept.Core.Engines;
using TMConcept.Core.Models;
using TMConcept.Core.Settings;
using TMConcept.Desktop.Localization;

namespace TMConcept.Desktop.Components;

/// <summary>The licence of a video engine that asks for one (Remotion: source-available, not open source), before its first video.</summary>
public sealed class RemotionLicenseTerms(IEnumerable<IVideoEngine> engines, Localizer text) : ILicenseTerms
{
    private readonly IReadOnlyList<IVideoEngine> _engines = engines.ToList();

    /// <inheritdoc />
    public int Order => 0;

    /// <inheritdoc />
    public LicenseQuestion? For(CatalogModel? model, EngineKind? engine) =>
        engine is { } kind && _engines.FirstOrDefault(e => e.Kind == kind) is { NeedsLicenseConsent: true }
            ? new LicenseQuestion(LicenseTermKeys.Remotion, text["engines.license.title"], text["engines.license.message"], "the Remotion license")
            : null;
}
