using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace TMConcept.Speech.Speech;

/// <summary>
/// A sherpa-onnx voice (Supertonic, Kokoro, Pocket TTS and the other archives): asked last and taking any folder, as the worker did before
/// the other models came. Its libraries are loaded from the tools folder by full path, once per process (<see cref="ISherpaLibrary"/>).
/// </summary>
internal sealed class SherpaWorkerModel(ISherpaLibrary library, Core.Speech.IWaveFile waves) : IWorkerModel
{
    /// <inheritdoc />
    public int Order => 3;

    /// <inheritdoc />
    public bool IsHere() => true;

    /// <inheritdoc />
    public IWorkerSession Load(string libraryFolder, int threads, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        var loading = Stopwatch.StartNew();
        var missing = library.Files.FirstOrDefault(f => !File.Exists(Path.Combine(libraryFolder, f)));
        if (missing is not null)
        {
            throw new FileNotFoundException("The speech library " + missing + " is missing.", missing);
        }

        library.Use(libraryFolder);
        var synthesizer = new SherpaSynthesizer(threads);
        logger.LogInformation("Voice libraries loaded in {Ms} ms", loading.ElapsedMilliseconds);
        return new SherpaWorkerSession(synthesizer, waves);
    }
}
