namespace TMConcept.Core.Music;

/// <summary>
/// Reads the written words for a music model (music 2, 3 Dec 2026): every bracketed tag is matched against the model's own tags
/// (<see cref="IMusicAbilities.LyricTags"/>) by the tag as the model writes it or by one of its names on screen (<c>[koro]</c> = ACE-Step's
/// <c>[Chorus]</c>); a model that reads its tags as text (<see cref="IMusicAbilities.KeepsUnknownTags"/>) also takes them combined with
/// " - " (ACE-Step's <c>[Chorus - whispered]</c>). The words box colours the pieces and <see cref="IMusicModel.Compose"/> sends what they say.
/// Pure.
/// </summary>
public interface IMusicLyricsReader
{
    /// <summary>The pieces of <paramref name="lyrics"/> for a model of <paramref name="abilities"/>, in order (their texts make up the words).</summary>
    IReadOnlyList<IMusicLyricToken> Read(string lyrics, IMusicAbilities abilities, IMusicTagNames names);

    /// <summary>The words the model gets: every piece's <see cref="IMusicLyricToken.Written"/>, lines left empty by a dropped tag removed.</summary>
    string Written(IReadOnlyList<IMusicLyricToken> tokens);
}
