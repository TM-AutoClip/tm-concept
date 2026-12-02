using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace TMConcept.Speech.Speech;

/// <summary>
/// The speech worker: the app's own program started again as <c>TMConcept --speech-worker &lt;library folder&gt; &lt;threads&gt;</c> in the
/// model folder. It loads the model of its folder on the first request, then reads one JSON request per line from standard input
/// (UTF-8) and answers one JSON line per request on standard output. It ends when its input closes (the app closed it or the app is gone).
/// The window process never loads the native speech libraries: their memory is the worker's and goes away with it, and a native failure
/// (sherpa-onnx ends the process on some errors) cannot take the window down. It writes its own log file (the app passes the folder in
/// <see cref="LogDirectoryVariable"/>): start, model load, each scene's length and time (never its text), failures and the end.
/// <para>0.1.84 (code layout): built by the worker process's own container (<see cref="SpeechWorkerModule"/>); the model of the folder is the
/// first of the registered <see cref="IWorkerModel"/>s (by their order) whose files are there, instead of an if/else chain here. The
/// requests, answers, exit codes and log lines are the same.</para>
/// </summary>
public sealed class SpeechWorker(IEnumerable<IWorkerModel> models) : ISpeechWorker
{
    /// <summary>The first argument that starts the worker instead of the window.</summary>
    public const string Argument = "--speech-worker";

    /// <summary>The environment variable that names the log folder of the worker (the app's own; empty: no log file).</summary>
    public const string LogDirectoryVariable = "TMCONCEPT_LOG_DIR";

    /// <summary>
    /// The environment variable that names the app's library folder (1 Dec 2026, plan G7): the worker's log masks it and the profile and video
    /// folder names under it the way the app's log does (before, only a problem report masked them in the worker's file).
    /// </summary>
    public const string LibraryDirectoryVariable = "TMCONCEPT_LIBRARY_DIR";

    private readonly IReadOnlyList<IWorkerModel> _models = [.. (models ?? throw new ArgumentNullException(nameof(models))).OrderBy(m => m.Order)];

    /// <summary>The worker's models in the order it asks them.</summary>
    public IReadOnlyList<IWorkerModel> Models => _models;

    /// <inheritdoc />
    public int Run(IReadOnlyList<string> arguments, Stream input, Stream output, TextWriter error, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);
        if (arguments.Count != 3 || arguments[0] != Argument || !int.TryParse(arguments[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var threads))
        {
            error.WriteLine("usage: " + Argument + " <library folder> <threads>");
            logger.LogError("The speech worker was started with wrong arguments ({Count})", arguments.Count);
            return 2;
        }

        logger.LogInformation("Speech worker started ({Threads} threads)", threads);

        var utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        using var reader = new StreamReader(input, utf8);
        using var writer = new StreamWriter(output, utf8) { AutoFlush = true, NewLine = "\n" };
        IWorkerSession? session = null;
        try
        {
            while (reader.ReadLine() is { } line)
            {
                if (line.Length == 0)
                {
                    continue;
                }

                SpeechWorkerReply reply;
                try
                {
                    session ??= Load(arguments[1], Math.Clamp(threads, 1, 16), logger);
                    var request = JsonSerializer.Deserialize(line, SpeechWorkerJsonContext.Default.SpeechWorkerRequest) ?? throw new JsonException("Empty request.");
                    var watch = System.Diagnostics.Stopwatch.StartNew();
                    if (request.Texts is { } texts)
                    {
                        reply = session.Embed(texts);
                        logger.LogInformation("Embedded {Count} texts in {Ms} ms", texts.Count, watch.ElapsedMilliseconds);
                        writer.WriteLine(JsonSerializer.Serialize(reply, SpeechWorkerJsonContext.Default.SpeechWorkerReply));
                        continue;
                    }

                    reply = session.Speak(request, logger);
                    if (reply.Ok)
                    {
                        logger.LogInformation("Scene spoken ({Language}, {Characters} characters): {AudioMs} ms of audio in {Ms} ms", request.Language,
                            request.Text.Length, reply.DurationMs, watch.ElapsedMilliseconds);
                        if (reply.Skipped is { Count: > 0 } skipped)
                        {
                            // Only the count: the words come from the user's concept.
                            logger.LogWarning("The dictionary voice does not know {Count} words of the scene; they are left out of the audio", skipped.Count);
                        }
                    }
                    else
                    {
                        logger.LogError("The voice could not speak a scene ({Code}): {Error}", reply.Code, reply.Error);
                    }
                }
                catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException or FileNotFoundException or InvalidDataException
                    or InvalidOperationException)
                {
                    // The libraries or the model cannot be used: answer once with the reason and stop.
                    error.WriteLine("speech worker: " + ex.GetType().Name + ": " + ex.Message);
                    logger.LogError(ex, "The voice libraries or the model could not be loaded; the speech worker stops");
                    writer.WriteLine(JsonSerializer.Serialize(new SpeechWorkerReply(false, 0, "model", ex.Message), SpeechWorkerJsonContext.Default.SpeechWorkerReply));
                    return 3;
                }
                catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or ArgumentException)
                {
                    error.WriteLine("speech worker: " + ex.GetType().Name + ": " + ex.Message);
                    logger.LogError(ex, "A speech request failed");
                    reply = new SpeechWorkerReply(false, 0, "engine", ex.Message);
                }

                writer.WriteLine(JsonSerializer.Serialize(reply, SpeechWorkerJsonContext.Default.SpeechWorkerReply));
            }

            logger.LogInformation("The speech worker's input closed; it ends");
            return 0;
        }
        finally
        {
            session?.Dispose();
        }
    }

    // The first model (by its order) whose files are in the worker's folder; the sherpa-onnx voice takes any folder.
    private IWorkerSession Load(string libraryFolder, int threads, ILogger logger) =>
        (_models.FirstOrDefault(m => m.IsHere()) ?? throw new InvalidOperationException("The speech worker has no model for its folder."))
            .Load(libraryFolder, threads, logger);
}
