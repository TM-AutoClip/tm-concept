using TMConcept.Core.DiskSpace;
using TMConcept.Core.Profiles;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Documents;

/// <summary>
/// The removals (<see cref="IDocumentRemoval"/>): a delete asks first and says its outcome; the research pages are listed and taken away
/// together; a subclass makes the storage manager's items and removes them.
/// </summary>
public abstract class DocumentRemovalBase : IDocumentRemoval
{
    /// <inheritdoc />
    public async Task<(string Line, bool Error)?> DeleteAsync(DocumentRowViewModel row, string profileName)
    {
        ArgumentNullException.ThrowIfNull(row);
        var item = await ItemAsync(row, profileName).ConfigureAwait(true);
        return await AskAsync(row, item).ConfigureAwait(true) ? await RemoveOneAsync(row, item).ConfigureAwait(true) : null;
    }

    /// <inheritdoc />
    public async Task<string> RemoveAsync(IReadOnlyCollection<Guid> ids, Profile profile)
    {
        ArgumentNullException.ThrowIfNull(ids);
        ArgumentNullException.ThrowIfNull(profile);
        var items = await ItemsAsync(ids, profile).ConfigureAwait(true);
        return items.Count == 0 ? string.Empty : await RemoveManyAsync(items).ConfigureAwait(true);
    }

    /// <summary>The storage manager's item of <paramref name="row"/>'s document, with the size of its copy.</summary>
    protected abstract Task<IDiskItem> ItemAsync(DocumentRowViewModel row, string profileName);

    /// <summary>Asks whether <paramref name="row"/>'s document goes (with its size).</summary>
    protected abstract Task<bool> AskAsync(DocumentRowViewModel row, IDiskItem item);

    /// <summary>Removes one document; the line to show and whether it is an error.</summary>
    protected abstract Task<(string Line, bool Error)?> RemoveOneAsync(DocumentRowViewModel row, IDiskItem item);

    /// <summary>The storage manager's items of the listed documents among <paramref name="ids"/>.</summary>
    protected abstract Task<IReadOnlyList<IDiskItem>> ItemsAsync(IReadOnlyCollection<Guid> ids, Profile profile);

    /// <summary>Removes <paramref name="items"/>; the reason when some could not be taken away (empty = all went).</summary>
    protected abstract Task<string> RemoveManyAsync(IReadOnlyList<IDiskItem> items);
}
