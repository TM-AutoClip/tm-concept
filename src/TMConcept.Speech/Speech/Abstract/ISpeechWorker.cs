using Microsoft.Extensions.Logging;

namespace TMConcept.Speech.Speech;

/// <summary>The speech worker: reads one JSON request per line and answers one JSON line per request with the model of its folder.</summary>
public interface ISpeechWorker
{
    /// <summary>Runs the worker; returns the exit code (0: input closed; 2: wrong arguments; 3: the libraries or the model could not be loaded).</summary>
    int Run(IReadOnlyList<string> arguments, Stream input, Stream output, TextWriter error, ILogger logger);
}
