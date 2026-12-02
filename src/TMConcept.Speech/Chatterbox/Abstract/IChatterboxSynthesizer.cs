namespace TMConcept.Speech.Chatterbox;

/// <summary>The Chatterbox voice loaded in the speech worker.</summary>
internal interface IChatterboxSynthesizer : IDisposable
{
    /// <summary>How long each graph took to load, for the log.</summary>
    string LoadTimes { get; }

    /// <summary>The library version, for the log.</summary>
    string RuntimeVersion { get; }

    /// <summary>Speech tokens of the last call.</summary>
    int LastTokens { get; }

    /// <summary>Times of the last call's stages.</summary>
    (long Sample, long Language, long Decoder) LastTimes { get; }

    /// <summary>Speaks <paramref name="text"/> in the voice of <paramref name="reference"/>.</summary>
    float[] Speak(string text, string languageCode, float[] reference);
}
