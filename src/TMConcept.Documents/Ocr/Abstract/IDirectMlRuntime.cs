namespace TMConcept.Documents.Ocr;

/// <summary>The loaded DirectML ONNX Runtime: opens a network, runs it, closes it.</summary>
internal interface IDirectMlRuntime
{
    /// <summary>The runtime's version.</summary>
    string Version { get; }

    /// <summary>Opens a network file: its session and its input and output names.</summary>
    (IntPtr Session, string Input, string Output) Open(string file);

    /// <summary>Runs a session on one tensor.</summary>
    (float[] Data, int[] Shape) Run(IntPtr session, string input, string output, float[] data, int[] shape);

    /// <summary>Closes a session.</summary>
    void Close(IntPtr session);
}
