namespace TMConcept.Core.AppOllama;

/// <summary>The read side of <see cref="AppOllamaLayout"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IAppOllamaLayout
{
    /// <summary>The models folder (<c>&lt;tools&gt;/ollama-models</c>): <c>manifests/</c> and <c>blobs/</c>.</summary>
    string ModelsDirectory { get; }

    /// <summary>The home folder of its server (<c>&lt;tools&gt;/ollama-home</c>).</summary>
    string HomeDirectory { get; }
}
