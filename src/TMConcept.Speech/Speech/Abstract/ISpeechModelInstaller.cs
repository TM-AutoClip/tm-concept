using TMConcept.Core.Tools;

namespace TMConcept.Speech.Speech;

/// <summary>
/// Downloads a pinned voice model (SHA-256 checked before unpacking) into <c>&lt;tools&gt;/speech/&lt;name&gt;</c>, only after consent (0.1.84:
/// the sherpa-onnx voices talk to this contract, not to the class).
/// </summary>
public interface ISpeechModelInstaller
{
    /// <summary>The model folder (inside the archive's root).</summary>
    string Folder(ToolArchive model);

    /// <summary>Where the model's archive is downloaded to (deleted after unpacking).</summary>
    string DownloadFile(ToolArchive model);

    /// <summary>Whether the model is installed.</summary>
    bool Ready(ToolArchive model);

    /// <summary>Installs <paramref name="model"/>; refused unless <paramref name="agreed"/>.</summary>
    Task InstallAsync(ToolArchive model, bool agreed, IProgress<ToolProgress>? progress, CancellationToken cancellationToken);
}
