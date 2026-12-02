namespace TMConcept.Core.AppOllama;

/// <summary>The read side of <see cref="AppOllamaLaunch"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IAppOllamaLaunch
{
    /// <summary>The <c>ollama</c> program of the app's copy.</summary>
    string Executable { get; }

    /// <summary>The folder it starts in (its own install folder).</summary>
    string WorkingDirectory { get; }

    /// <summary>The port it listens on (127.0.0.1 only; never the user's Ollama port).</summary>
    int Port { get; }

    /// <summary>The variables set for it (every inherited <c>OLLAMA_*</c> variable is removed first).</summary>
    IReadOnlyDictionary<string, string> Environment { get; }
}
