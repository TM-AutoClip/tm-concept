using System.Reflection;
using System.Runtime.InteropServices;

namespace TMConcept.Speech.Speech;

/// <summary>
/// The sherpa-onnx C API calls the speech worker needs (layout of the 2.0.1 header, checked against the official C# wrapper of 2.0.1). The
/// libraries are not part of the app: they are the official release files in the tools folder, loaded by full path (ONNX Runtime first,
/// which the C API library needs). Only the speech worker process loads them, never the window process.
/// <para>0.1.84 (code layout): one instance in the speech worker's container (<see cref="ISherpaLibrary"/>) holds the folder and the loaded
/// library; the process can set the resolver of this assembly once, so the worker's container makes exactly one. The calls themselves stay
/// static declarations (generated marshalling).</para>
/// </summary>
internal sealed partial class SherpaNative : ISherpaLibrary
{
    private const string Library = "sherpa-onnx-c-api";
    private readonly Lock _gate = new();
    private string? _folder;
    private IntPtr _handle;

    /// <inheritdoc />
    public IReadOnlyList<string> Files => [FileName("onnxruntime"), FileName(Library)];

    /// <inheritdoc />
    public void Use(string folder)
    {
        ArgumentException.ThrowIfNullOrEmpty(folder);
        lock (_gate)
        {
            if (_folder is not null)
            {
                if (!string.Equals(_folder, folder, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException("The speech libraries are already loaded from another folder.");
                }

                return;
            }

            _folder = folder;
            NativeLibrary.SetDllImportResolver(typeof(SherpaNative).Assembly, Resolve);
        }
    }

    /// <inheritdoc />
    public string FileName(string name) => OperatingSystem.IsWindows() ? name + ".dll" : "lib" + name + ".so";

    [LibraryImport(Library)]
    internal static partial IntPtr SherpaOnnxCreateOfflineTts(in SherpaTtsConfig config);

    [LibraryImport(Library)]
    internal static partial void SherpaOnnxDestroyOfflineTts(IntPtr tts);

    [LibraryImport(Library, StringMarshalling = StringMarshalling.Utf8)]
    internal static partial IntPtr SherpaOnnxOfflineTtsGenerateWithConfig(IntPtr tts, string text, in SherpaGenerationConfig config, IntPtr callback,
        IntPtr argument);

    [LibraryImport(Library)]
    internal static partial void SherpaOnnxDestroyOfflineTtsGeneratedAudio(IntPtr audio);

    private IntPtr Resolve(string name, Assembly assembly, DllImportSearchPath? searchPath)
    {
        if (name != Library)
        {
            return IntPtr.Zero;
        }

        lock (_gate)
        {
            if (_handle == IntPtr.Zero)
            {
                var folder = _folder ?? throw new InvalidOperationException("The speech library folder is not set.");
                NativeLibrary.Load(Path.Combine(folder, FileName("onnxruntime")));
                _handle = NativeLibrary.Load(Path.Combine(folder, FileName(Library)));
            }

            return _handle;
        }
    }
}
