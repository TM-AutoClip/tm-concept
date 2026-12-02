namespace TMConcept.Speech.AhenkCep;

/// <summary>The Ahenk Cep voice loaded in the speech worker.</summary>
internal interface IAhenkCepSynthesizer : IDisposable
{
    /// <summary>The library version, for the log.</summary>
    string RuntimeVersion { get; }

    /// <summary>Pieces and latent frames of the last call, for the log.</summary>
    (int Pieces, int Frames) Last { get; }

    /// <summary>Speaks <paramref name="text"/> in a style at a speed; mono samples.</summary>
    float[] Speak(string text, int style, double speed, ulong seed = 0);
}
