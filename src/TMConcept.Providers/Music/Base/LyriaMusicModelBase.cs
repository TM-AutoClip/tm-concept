using TMConcept.Core.Models;
using TMConcept.Core.Music;

namespace TMConcept.Providers.Music;

/// <summary>
/// What the Google Lyria models share (music 1; the music generation page of aistudio.google.com, read on 3 Dec 2026): the prompt in any
/// language ("lyrics are generated in the language of the prompt"), words and the <c>[Verse]</c>, <c>[Chorus]</c>, <c>[Bridge]</c> tags inside
/// the prompt, no documented negative prompt, seed or setting. Each model's own sealed class says how its length comes about
/// (<see cref="LyriaClipMusicModel"/>, <see cref="LyriaSongMusicModel"/>; review of music 1: one class chose between the two by the catalog's
/// length); <see cref="LyriaMusicGenerator"/> chooses the class of a catalog entry.
/// </summary>
public abstract class LyriaMusicModelBase(CatalogModel catalog) : MusicModelBase(catalog)
{
    /// <summary>The section tags the page documents inside the prompt.</summary>
    protected static IReadOnlyList<string> Tags { get; } = ["[Verse]", "[Chorus]", "[Bridge]"];

    /// <inheritdoc />
    protected sealed override void Declare()
    {
        // No settings: the API documents none besides the prompt.
    }
}
