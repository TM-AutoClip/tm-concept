namespace TMConcept.Core.Paths;

/// <summary>The contract of <see cref="FileCopier"/>: copies a file asynchronously.</summary>
public interface IFileCopier
{
    /// <summary>Copies <paramref name="source"/> to <paramref name="target"/> (<paramref name="mode"/>: create anew or overwrite).</summary>
    Task CopyAsync(string source, string target, FileMode mode, CancellationToken cancellationToken);
}
