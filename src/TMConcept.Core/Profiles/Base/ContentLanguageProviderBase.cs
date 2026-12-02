namespace TMConcept.Core.Profiles;

/// <summary>The common part of <see cref="IContentLanguageProvider"/>: the profile's language comes first, the interface's second.</summary>
public abstract class ContentLanguageProviderBase : IContentLanguageProvider
{
    /// <inheritdoc />
    public abstract OutputLanguage Of(string? code);

    /// <inheritdoc />
    public abstract string ForInterface(string? interfaceLanguage);

    /// <inheritdoc />
    public string PromptLanguage(string? code) => Of(code).PromptLanguage;

    /// <inheritdoc />
    public string Of(Profile? profile, string? interfaceLanguage) => profile?.ContentLanguage ?? ForInterface(interfaceLanguage);
}
