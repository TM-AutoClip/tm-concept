namespace TMConcept.Speech.Embeddings;

/// <summary>One loaded ONNX graph.</summary>
internal interface IOnnxSession : IDisposable
{
    /// <summary>The graph's input names.</summary>
    IReadOnlyList<string> Inputs { get; }

    /// <summary>The graph's output names.</summary>
    IReadOnlyList<string> Outputs { get; }
}
