using TMConcept.Core.Components;
using TMConcept.Core.Tools;
using TMConcept.Speech.Python;

namespace TMConcept.Speech.Components;

/// <summary>
/// The packages of one Python environment (after the Python). With PyTorch (<see cref="PythonEnvironment.UsesPyTorch"/>: every voice and
/// music family) the CUDA build of PyTorch on a computer with an NVIDIA card (about 4 GB), the processor build otherwise (under 1 GB); without
/// it (music 5's sound cleaning) only PyPI's packages. Its download line says how large it is, which build it is and where it comes from.
/// </summary>
public sealed class PythonEnvironmentComponent(PythonEnvironment environment, IPythonInstaller installer, IPythonLayout layout) : IComponent
{
    /// <summary>The component code of an environment.</summary>
    public static string CodeOf(string key) => ComponentCodes.PythonEnvironmentPrefix + key;

    /// <inheritdoc />
    public string Code => CodeOf(environment.Key);

    /// <inheritdoc />
    public string Name => environment.Name + " Python packages";

    /// <inheritdoc />
    public IReadOnlyList<string> DependsOn { get; } = [ComponentCodes.Python];

    /// <summary>
    /// Supported when a lock is shipped for the build this computer gets: a card-only environment (no processor lock shipped, 28 Nov 2026: the
    /// local music models) only with a usable NVIDIA card.
    /// </summary>
    public bool Supported => installer.Files.HasLock(environment, installer.Backend(environment));

    /// <inheritdoc />
    public bool Ready => installer.EnvironmentReady(environment);

    /// <inheritdoc />
    public IReadOnlyList<ComponentDownload> Downloads()
    {
        if (Ready)
        {
            return [];
        }

        var cuda = installer.Backend(environment) == environment.CudaBackend;

        // Music 5: an environment without PyTorch (noisereduce's) names no PyTorch build and comes from PyPI only; the environment declares
        // it (review of music 5: the package names are not parsed).
        if (!environment.UsesPyTorch)
        {
            return [new ComponentDownload(Name, "pypi.org", cuda ? environment.CudaBytes : environment.CpuBytes)];
        }

        return [new ComponentDownload(Name + (cuda ? $" (PyTorch for NVIDIA CUDA {PythonInstaller.CudaVersion(environment.CudaBackend)}; large)" : " (PyTorch for the processor)"),
            "download.pytorch.org, pypi.org", cuda ? environment.CudaBytes : environment.CpuBytes)];
    }

    /// <inheritdoc />
    public IReadOnlyList<string> Folders() => [layout.EnvironmentFolder(environment.Key)];

    /// <inheritdoc />
    public Task RefreshAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <inheritdoc />
    public Task InstallAsync(IProgress<ToolProgress>? progress, CancellationToken cancellationToken) =>
        installer.InstallEnvironmentAsync(environment, progress, cancellationToken);
}
