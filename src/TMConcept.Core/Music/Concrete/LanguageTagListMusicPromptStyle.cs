namespace TMConcept.Core.Music;

/// <summary>
/// A tag list led by the words' language for a sung piece (review of music 2, split from the tag list): YuE2's card writes its style as
/// <c>English, jazz-funk, warm lead vocal, Rhodes, bass and drums</c>.
/// </summary>
/// <param name="separator">What joins the tags.</param>
public sealed class LanguageTagListMusicPromptStyle(string separator) : TagListMusicPromptStyleBase(separator, string.Empty)
{
    /// <inheritdoc />
    public override string Layout =>
        "a list of short tags (the sung language first, then voice, genre, moods, instruments), not sentences; no tempo, key or structure";

    /// <inheritdoc />
    protected override string Lead(IMusicPromptParts parts)
    {
        ArgumentNullException.ThrowIfNull(parts);
        return parts.Sung && parts.LyricsLanguage.Length > 0 ? LanguageName(parts.LyricsLanguage) : string.Empty;
    }
}
