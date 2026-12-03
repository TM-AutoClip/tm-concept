namespace TMConcept.Core.Music;

/// <summary>How a music model's length comes about (music 1; its text is <c>music.length.&lt;name in lower case&gt;</c>). Never written to disk.</summary>
public enum MusicLengthKind
{
    /// <summary>It makes the asked length, up to its longest (AudioLDM 2, MusicGen, ACE-Step, ElevenLabs).</summary>
    Asked,

    /// <summary>It always makes its own fixed length; the piece is cut (MAGNeT, Lyria 3 Clip, DiffRhythm's base models).</summary>
    Fixed,

    /// <summary>It chooses its length itself, from the words or its structure (SongGeneration, YuE, Lyria 3.5).</summary>
    Own,
}
