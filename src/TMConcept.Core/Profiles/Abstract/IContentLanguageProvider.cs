namespace TMConcept.Core.Profiles;

/// <summary>
/// The one place that answers which content language the work is in (code layout 3, 0.1.86: the pages and services had their own
/// <c>== "tr" ? Turkish : English</c> branches, each with its own fallback). An output language's definition, the language its model prompts
/// are written in, and the language a new profile (or a page without a profile) starts with from the interface language.
/// </summary>
public interface IContentLanguageProvider
{
    /// <summary>The output language of <paramref name="code"/>; an unknown code gets the English rates and English prompts.</summary>
    OutputLanguage Of(string? code);

    /// <summary>The language of the model prompts for <paramref name="code"/>: its own when the app has prompts in it, else English.</summary>
    string PromptLanguage(string? code);

    /// <summary>
    /// The content language that goes with the interface language <paramref name="interfaceLanguage"/>: the same language when videos can be
    /// made in it, else English (a new profile starts with it).
    /// </summary>
    string ForInterface(string? interfaceLanguage);

    /// <summary>The content language of <paramref name="profile"/>; without a profile the one of the interface language.</summary>
    string Of(Profile? profile, string? interfaceLanguage);
}
