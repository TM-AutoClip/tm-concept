using TMConcept.Core.Models;
using TMConcept.Core.Music;

namespace TMConcept.Providers.Music;

/// <summary>
/// What the Google Lyria models share (music 1; the music generation page of aistudio.google.com, read on 3 Dec 2026): the prompt in any
/// language ("lyrics are generated in the language of the prompt"), words and the <c>[Verse]</c>, <c>[Chorus]</c>, <c>[Bridge]</c> tags inside
/// the prompt, no documented negative prompt, seed or setting. Each model's own sealed class says how its length comes about and how its
/// prompt is laid out (<see cref="LyriaClipMusicModel"/>, <see cref="LyriaSongMusicModel"/>; review of music 1: one class chose between the
/// two by the catalog's length); <see cref="LyriaMusicGenerator"/> chooses the class of a catalog entry. Music 2 (the page's best practices:
/// "Mention instruments, BPM, key, mood, and structure"): the prompt leads with the genre, then mood, instruments, the tempo, the key, the
/// voice and the structure; the user's words follow "with the following lyrics:" (the page's custom lyrics example), in sections tagged
/// <c>[Verse]</c>, <c>[Chorus]</c>, <c>[Bridge]</c> (the tags the page names; its example numbers the verses, <c>[Verse 2]</c>, which passes).
/// Review of music 2 (the page read again on 3 Dec 2026): <c>[Intro]</c> and <c>[Outro]</c> are not tags of the page, only labels after the
/// timestamps of its timing example ("[0:00 - 0:10] Intro: …"), so they are no longer offered as Lyria's own (written ones are sent as
/// written and flagged). Without words it writes its own in the prompt's language; "Instrumental only, no vocals" keeps it without words.
/// No exclusion or negative prompt is documented for this request, so the themes to leave out are not offered.
/// </summary>
public abstract class LyriaMusicModelBase(CatalogModel catalog) : MusicModelBase(catalog)
{
    /// <summary>The section tags the music generation page names (<c>[Verse]</c>, <c>[Chorus]</c>, <c>[Bridge]</c>).</summary>
    protected static IReadOnlyList<IMusicLyricTag> Tags { get; } =
    [
        new MusicLyricTag("verse", "[Verse]"), new MusicLyricTag("chorus", "[Chorus]"), new MusicLyricTag("bridge", "[Bridge]"),
    ];

    /// <summary>The detail fields the prompt guide names.</summary>
    protected const MusicPromptField PromptFields = MusicAbilities.Described | MusicPromptField.Tempo | MusicPromptField.Key | MusicPromptField.Vocal
        | MusicPromptField.Structure;

    /// <inheritdoc />
    protected sealed override void Declare()
    {
        // No settings: the API documents none besides the prompt.
    }
}
