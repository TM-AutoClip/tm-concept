namespace TMConcept.Speech.AhenkCep;

/// <summary>Ahenk Cep's text side: the model's characters, pieces with their pauses and the ids of each piece.</summary>
internal interface IAhenkCepText
{
    /// <summary>The pieces of a scene's spoken text at <paramref name="speed"/>.</summary>
    IReadOnlyList<AhenkCepPiece> Pieces(string spoken, double speed);

    /// <summary>The text in the model's characters.</summary>
    string Alphabet(string text);

    /// <summary>The pieces of <paramref name="text"/> with the pause after each.</summary>
    IReadOnlyList<(string Text, double Pause)> Chunk(string text, double speed);

    /// <summary>A piece with a full stop at its end.</summary>
    string Finish(string piece);

    /// <summary>The ids, the word of each character and the word starts of a piece.</summary>
    (long[] Ids, long[] Words, long[] WordStarts) Piece(string text);
}
