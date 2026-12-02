namespace TMConcept.Speech.Speech;

/// <summary>The sherpa-onnx libraries of the speech worker: which files they are and the folder they are loaded from (once per process).</summary>
public interface ISherpaLibrary
{
    /// <summary>The library files that must be in the folder.</summary>
    IReadOnlyList<string> Files { get; }

    /// <summary>Points the calls at the library folder (once per process; a second, different folder is an error).</summary>
    void Use(string folder);

    /// <summary>The file name of a library on this system ("onnxruntime" → onnxruntime.dll / libonnxruntime.so).</summary>
    string FileName(string name);
}
