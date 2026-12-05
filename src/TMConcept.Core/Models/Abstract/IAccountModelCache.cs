namespace TMConcept.Core.Models;

/// <summary>The last model list read from each provider that lists its models (encrypted database; no schema of its own).</summary>
public interface IAccountModelCache
{
    /// <summary>The saved ids of <paramref name="provider"/>; null when none were saved.</summary>
    Task<IReadOnlyList<string>?> GetAsync(string provider, CancellationToken cancellationToken);

    /// <summary>Replaces the saved ids of <paramref name="provider"/>.</summary>
    Task SaveAsync(string provider, IReadOnlyList<string> ids, CancellationToken cancellationToken);
}
