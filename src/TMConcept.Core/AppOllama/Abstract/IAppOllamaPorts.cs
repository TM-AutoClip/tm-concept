namespace TMConcept.Core.AppOllama;

/// <summary>The contract of <see cref="AppOllamaPorts"/> (code layout 3, 0.1.86: was a static class; now a service of the app's container).</summary>
public interface IAppOllamaPorts
{
    /// <summary>
    /// The port to use: <paramref name="isFree"/> answers whether a port can be listened on now, <paramref name="anyFree"/> gives a free port
    /// from the system (asked at most a few times when it keeps naming a port that is not allowed).
    /// </summary>
    int Choose(Func<int, bool> isFree, Func<int> anyFree, int preferred = AppOllamaDefaults.Port);

    /// <summary>Whether <paramref name="port"/> may be used (a real port, never the user's Ollama port).</summary>
    bool Allowed(int port);
}
