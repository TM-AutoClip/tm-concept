namespace TMConcept.Desktop.Catalog;

/// <summary>What <see cref="RemoteCatalogUpdater"/> does for the rest of the app (code layout 4, 0.1.87: every class of the desktop app is bound to an interface of ours; its users take this contract).</summary>
public interface IRemoteCatalogUpdater
{
    /// <summary>The running version (a file whose <c>minApp</c> is newer is refused).</summary>
    string Current { get; }

    /// <summary>The folder of the kept copy.</summary>
    string Folder { get; }

    /// <summary>
    /// Adds the models of the kept copy (checked again: a copy from an older app, or a damaged one, is not used); null when there is none or
    /// it was refused. Called once at start, before the model lists are read; never throws for the copy.
    /// </summary>
    RemoteCatalog? ApplySaved();

    /// <summary>
    /// Reads the repository file when the last read is a day old or more (<paramref name="force"/> skips the wait); returns whether it was read.
    /// Never throws for a network, file or content problem: it is logged and the kept copy stays.
    /// </summary>
    Task<bool> UpdateAsync(bool force, CancellationToken cancellationToken);
}
