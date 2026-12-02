using TMConcept.Core.Hardware;

namespace TMConcept.Engines.AppOllama;

/// <summary>Which graphics backends of an unpacked Ollama package this computer keeps (the others are deleted after unpacking).</summary>
public interface IAppOllamaBackends
{
    /// <summary>The backends to keep on a computer with <paramref name="report"/>.</summary>
    IReadOnlyList<string> Keep(GpuReport report);

    /// <summary>Whether a folder of <c>lib/ollama/</c> is a graphics backend (only those are ever deleted).</summary>
    bool IsBackend(string folderName);

    /// <summary>
    /// The backend folders under <paramref name="libraryFolder"/> (<c>lib/ollama</c>) that this computer does not need (the caller deletes
    /// them). Empty when the folder does not exist.
    /// </summary>
    IReadOnlyList<string> Unneeded(string libraryFolder, GpuReport report);

    /// <summary>
    /// The backend folder an archive entry lies in (<c>lib/ollama/cuda_v12/ggml-cuda.dll</c> → <c>cuda_v12</c>, with any folder above
    /// <c>lib</c>); null for an entry outside a backend folder (the program, the processor libraries).
    /// </summary>
    string? BackendOf(string entryName);
}
