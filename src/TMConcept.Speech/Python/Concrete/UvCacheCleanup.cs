using TMConcept.Core.Components;

namespace TMConcept.Speech.Python;

/// <summary>
/// <see cref="IInstallCleanup"/> of the Python installs: uv's cache (<c>tools/speech-py/cache</c>) is emptied after an install run. Within
/// one run the environments share it (PyTorch is downloaded once for all of them); after the run nothing of it stays.
/// </summary>
public sealed class UvCacheCleanup(IPythonInstaller python) : IInstallCleanup
{
    /// <inheritdoc />
    public Task<bool> CleanAsync(CancellationToken cancellationToken) => python.CleanCacheAsync(cancellationToken);
}
