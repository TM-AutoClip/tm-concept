namespace TMConcept.Core.Deletion;

/// <summary>The contract of <see cref="LibraryPruner"/> (code layout 3, 0.1.86: was a static class; now a service of the app's container).</summary>
public interface ILibraryPruner
{
    /// <summary>Removes the empty parents of each of <paramref name="removed"/> inside <paramref name="library"/>.</summary>
    void Prune(IEnumerable<string> removed, string library);
}
