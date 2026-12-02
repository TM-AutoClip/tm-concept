namespace TMConcept.Core.Profiles;

/// <summary>
/// <see cref="IContentLanguageProvider"/> over the fixed output languages (<see cref="ContentLanguages.Definitions"/>): no language is named in
/// the code, so a new output language or a new prompt language is one entry of that list.
/// </summary>
public sealed class ContentLanguageProvider : ContentLanguageProviderBase
{
    /// <inheritdoc />
    public override OutputLanguage Of(string? code) => OutputLanguages.Of(code);

    /// <inheritdoc />
    public override string ForInterface(string? interfaceLanguage) =>
        OutputLanguages.IsKnown(interfaceLanguage) ? interfaceLanguage! : ContentLanguages.English;
}
