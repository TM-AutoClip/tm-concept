using TMConcept.Core.Engines;
using TMConcept.Core.Models;

namespace TMConcept.Desktop.Components;

/// <summary>
/// Terms the user accepts once before something runs (S3, 28 Nov 2026, B11 of the code layout report): the Remotion licence, the Supertonic
/// voice's use restrictions, a local model's licence that is not plainly commercial. Each is a class of its own from DI; the answers go into
/// one set (<see cref="Core.Settings.AppSettings.AcceptedLicenses"/>) and only <see cref="IModelStartGate"/> asks. A new model or engine with
/// terms of its own = a new class, not a new setting and a new branch.
/// </summary>
public interface ILicenseTerms
{
    /// <summary>The order the questions come in when several apply (the lowest first).</summary>
    int Order { get; }

    /// <summary>The question for <paramref name="model"/> run with <paramref name="engine"/> (null: no engine is part of it); null when these terms do not apply.</summary>
    LicenseQuestion? For(CatalogModel? model, EngineKind? engine);
}
