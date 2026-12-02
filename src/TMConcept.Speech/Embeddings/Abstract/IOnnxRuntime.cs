namespace TMConcept.Speech.Embeddings;

/// <summary>ONNX Runtime's C API loaded from the tools folder.</summary>
internal interface IOnnxRuntime : IDisposable
{
    /// <summary>The library version.</summary>
    string Version { get; }
}
