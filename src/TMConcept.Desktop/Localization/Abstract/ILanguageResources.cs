using Avalonia.Controls;

namespace TMConcept.Desktop.Localization;

/// <summary>What <see cref="LanguageResources"/> does for the rest of the app (code layout 4, 0.1.87: every class of the desktop app is bound to an interface of ours; its users take this contract).</summary>
public interface ILanguageResources
{
    /// <summary>Adds the dictionary to the given merged dictionaries (the application's resources).</summary>
    void Attach(IList<IResourceProvider> mergedDictionaries);
}
