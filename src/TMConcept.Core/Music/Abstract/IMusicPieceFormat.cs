using System.Text.Json.Nodes;

namespace TMConcept.Core.Music;

/// <summary>
/// How the video's coding model asks for a generated piece (music 4, 3 Dec 2026; TODO "Müzik üretimi" (6)): which of the chosen music model's
/// detail fields it may fill (<see cref="Writable"/>: the genre, moods, instruments, tempo, key and structure the model reads; the free themes,
/// the exclusions and the voice stay the user's), what it is told to write with the app's words (<see cref="Ask"/>), the answer's JSON shape
/// (<see cref="Properties"/>) and the reading of an answer (<see cref="Read"/>: a word outside the vocabulary is dropped). The scene plan call
/// and the image prompt call use the same format, so a piece reads the same whichever call wrote it. Review of music 4: the one table of the
/// form's detail fields also gives each field's English name in the model's guide (<see cref="Names"/>), so a field is named in one place.
/// </summary>
public interface IMusicPieceFormat
{
    /// <summary>The English names of <paramref name="fields"/> in the form's order (the guide's "It reads" line, <see cref="IMusicModelGuide"/>).</summary>
    IReadOnlyList<string> Names(MusicPromptField fields);

    /// <summary>The fields of <paramref name="fields"/> the coding model may fill (none of them = it is asked nothing).</summary>
    MusicPromptField Writable(MusicPromptField fields);

    /// <summary>
    /// What to write in the music object for <paramref name="fields"/>, one line per field with the vocabulary's words (lines end with a line
    /// break); empty when it is asked nothing.
    /// </summary>
    string Ask(MusicPromptField fields);

    /// <summary>The answer's properties for <paramref name="fields"/> (strict: every one required; empty when it is asked nothing).</summary>
    JsonObject Properties(MusicPromptField fields);

    /// <summary>The piece of an answer's music object (unknown words, a tempo out of range dropped); null when nothing in it is usable.</summary>
    IMusicPiece? Read(JsonNode? node);

    /// <summary>The piece as an answer carries it (every field; a kept answer is read back by <see cref="Read"/>).</summary>
    JsonObject Json(IMusicPiece piece);
}
