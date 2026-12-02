namespace TMConcept.Speech.Embeddings;

/// <summary>One tensor of ONNX Runtime.</summary>
internal interface IOnnxValue : IDisposable
{
    /// <summary>The tensor's shape.</summary>
    long[] Shape();

    /// <summary>The tensor's numbers as floats.</summary>
    ReadOnlySpan<float> Floats();

    /// <summary>The tensor's numbers as longs.</summary>
    long[] Longs();
}
