namespace TMConcept.Core.Music;

/// <summary>
/// A piece of the written words as the chosen model reads it (music 2, <see cref="IMusicLyricsReader"/>): words, a tag it knows or a tag it
/// does not know; the words box colours each and the model gets <see cref="Written"/>.
/// </summary>
public interface IMusicLyricToken
{
    /// <summary>What it is.</summary>
    MusicLyricTokenKind Kind { get; }

    /// <summary>The text as the user wrote it (a tag with its brackets).</summary>
    string Text { get; }

    /// <summary>What the model gets for it: the words themselves, the model's own tag, an unknown tag as written or nothing.</summary>
    string Written { get; }
}
