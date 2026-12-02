namespace TMConcept.Speech.AhenkCep;

/// <summary>One piece of Ahenk Cep's text with its pause and ids.</summary>
internal interface IAhenkCepPiece
{
    /// <summary>The piece's text.</summary>
    string Text { get; }

    /// <summary>The pause after it, in seconds.</summary>
    double Pause { get; }

    /// <summary>The character ids.</summary>
    long[] Ids { get; }
}
