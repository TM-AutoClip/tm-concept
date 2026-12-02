namespace TMConcept.Speech.Speech;

/// <summary>A sherpa-onnx voice loaded in the speech worker.</summary>
internal interface ISherpaSynthesizer : IDisposable
{
    /// <summary>Whether the model is Kokoro.</summary>
    bool IsKokoro { get; }

    /// <summary>Whether the model is Pocket TTS.</summary>
    bool IsPocket { get; }

    /// <summary>Speaks <paramref name="text"/>; the samples and their rate.</summary>
    (float[] Samples, int SampleRate) Speak(string text, string language, int speaker, float speed, int steps, float[]? reference = null, int referenceRate = 0);
}
