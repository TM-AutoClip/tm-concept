using System.Globalization;

namespace TMConcept.Core.Music;

/// <summary>
/// The common part of the prompt styles (music 2): a text is cut to <see cref="MusicGenerationRules.MaxPromptCharacters"/> (the words that a
/// model reads inside the prompt come after the cut, they have their own limit), a language code is said by its English name, and the
/// instrumental note every style writes the same way. The two families build on it: a description (<see cref="DescriptionMusicPromptStyleBase"/>)
/// and a tag list (<see cref="TagListMusicPromptStyleBase"/>); a new layout is a new sealed style class over one of them.
/// </summary>
public abstract class MusicPromptStyleBase : IMusicPromptStyle
{
    /// <summary>
    /// What a piece without words asks for: the words the music page sent before music 2 and a video's music still sends
    /// (<see cref="MusicPromptBuilder"/> uses this constant; review of music 2: music 2 had dropped "no singing" without saying so).
    /// </summary>
    public const string InstrumentalNote = "instrumental only, no vocals, no singing";

    /// <inheritdoc />
    public abstract IMusicPrompt Compose(IMusicPromptParts parts);

    /// <inheritdoc />
    public abstract string Layout { get; }

    /// <summary><paramref name="items"/> without empty ones, joined by <paramref name="separator"/>.</summary>
    protected static string Join(string separator, IEnumerable<string> items) =>
        string.Join(separator, items.Select(i => i.Trim()).Where(i => i.Length > 0));

    /// <summary><paramref name="text"/> cut to <see cref="MusicGenerationRules.MaxPromptCharacters"/>.</summary>
    protected static string Cut(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return text.Length > MusicGenerationRules.MaxPromptCharacters ? text[..MusicGenerationRules.MaxPromptCharacters] : text;
    }

    /// <summary>The English name of the language <paramref name="code"/> ("tr" = "Turkish"); the code itself when .NET does not know it.</summary>
    protected static string LanguageName(string code)
    {
        ArgumentNullException.ThrowIfNull(code);
        try
        {
            return CultureInfo.GetCultureInfo(code).EnglishName;
        }
        catch (CultureNotFoundException)
        {
            return code;
        }
    }
}
