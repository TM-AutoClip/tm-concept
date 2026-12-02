namespace TMConcept.Speech.Speech;

/// <summary>The extra JSON of a sherpa-onnx voice that reads several languages.</summary>
internal interface ISpeechWorkerExtra
{
    /// <summary>The language code.</summary>
    string Lang { get; }
}
