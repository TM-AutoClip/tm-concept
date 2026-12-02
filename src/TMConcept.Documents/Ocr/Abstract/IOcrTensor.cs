namespace TMConcept.Documents.Ocr;

/// <summary>A tensor of the OCR networks: its values and its shape.</summary>
public interface IOcrTensor
{
    /// <summary>The values, row-major.</summary>
    float[] Data { get; }

    /// <summary>The shape.</summary>
    int[] Shape { get; }
}
