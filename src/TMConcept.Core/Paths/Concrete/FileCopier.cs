namespace TMConcept.Core.Paths;

/// <summary>
/// Copies a file asynchronously with a buffer of its own (0.1.88: was LibraryPaths.CopyAsync, the only disk work of that static class; its
/// path calculations stay there).
/// </summary>
public sealed class FileCopier : IFileCopier
{
    private const int CopyBufferBytes = 81920;

    /// <inheritdoc />
    public async Task CopyAsync(string source, string target, FileMode mode, CancellationToken cancellationToken)
    {
        await using var input = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.Read, CopyBufferBytes, useAsync: true);
        await using var output = new FileStream(target, mode, FileAccess.Write, FileShare.None, CopyBufferBytes, useAsync: true);
        await input.CopyToAsync(output, cancellationToken).ConfigureAwait(false);
    }
}
