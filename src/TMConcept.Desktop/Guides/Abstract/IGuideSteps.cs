namespace TMConcept.Desktop.Guides;

/// <summary>
/// A step-by-step guide of a provider (plan 0.1.98): the Gemini key tutorial, the Google Cloud own-project guide. The texts are language
/// keys (TR and EN); when the provider changes its screens only these keys change. A new guide is a new class registered in DI; the key page
/// and the guide window find it by <see cref="Provider"/> (<see cref="IGuideCatalog"/>), nothing else changes.
/// </summary>
public interface IGuideSteps
{
    /// <summary>The provider code the guide belongs to (one guide per provider).</summary>
    string Provider { get; }

    /// <summary>The language key of the guide's title.</summary>
    string TitleKey { get; }

    /// <summary>The steps in order.</summary>
    IReadOnlyList<IGuideStep> Steps { get; }

    /// <summary>Language keys of lines shown with the guide on every step and on the key page (warnings, notes); empty = none.</summary>
    IReadOnlyList<string> NoteKeys { get; }
}
