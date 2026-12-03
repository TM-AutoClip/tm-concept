namespace TMConcept.Core.Music;

/// <summary>What a piece of the written words is (music 2, <see cref="IMusicLyricsReader"/>). Never written to disk.</summary>
public enum MusicLyricTokenKind
{
    /// <summary>Words to sing (or line breaks).</summary>
    Text,

    /// <summary>A tag the chosen model knows (<c>[chorus]</c>, <c>[koro]</c>, <c>[Chorus - whispered]</c>).</summary>
    Tag,

    /// <summary>A bracketed tag the chosen model does not know (flagged on screen; sent as written or left out, as the model declares).</summary>
    Unknown,
}
