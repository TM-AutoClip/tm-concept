using Microsoft.Extensions.Logging;
using TMConcept.Core.DiskSpace;
using TMConcept.Core.Documents;
using TMConcept.Core.Profiles;
using TMConcept.Desktop.Dialogs;
using TMConcept.Desktop.DiskSpace;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Documents;

/// <inheritdoc cref="IDocumentRemoval" />
public sealed class DocumentRemoval(IDocumentLibrary library, IDiskCleaner cleaner, IConfirmDialog confirm, IAppText text, ILogger<DocumentRemoval> logger,
    Core.DiskSpace.IDiskSizes diskSizes)
    : DocumentRemovalBase
{
    /// <inheritdoc />
    protected override async Task<IDiskItem> ItemAsync(DocumentRowViewModel row, string profileName)
    {
        var file = row.Document.StoredFile.Length > 0 ? library.FileOf(row.Document) : string.Empty;
        var bytes = file.Length > 0 ? await Task.Run(() => diskSizes.Of(file)).ConfigureAwait(true) : 0;
        return new DocumentDiskItem(row.Document, profileName, library, bytes, file);
    }

    /// <inheritdoc />
    protected override async Task<bool> AskAsync(DocumentRowViewModel row, IDiskItem item) =>
        (await confirm.AskAsync(text["documents.delete.title"], text.Format("documents.delete.message", row.Title, ByteSizeText.Of(item.Bytes, text.Culture)),
            text["documents.delete"], danger: true).ConfigureAwait(true)).Confirmed;

    /// <inheritdoc />
    protected override async Task<(string Line, bool Error)?> RemoveOneAsync(DocumentRowViewModel row, IDiskItem item)
    {
        try
        {
            var result = await cleaner.RemoveAsync([item], CancellationToken.None).ConfigureAwait(true);
            return result.Busy ? (text["storage.busy"], true)
                : result.Failed.Count > 0 ? (text.Format("storage.item_failed", row.Title, result.Failed[0].Reason), true)
                : (text.Format("documents.deleted", row.Title), false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "The document could not be deleted");
            return (text.Format("documents.delete_failed", row.Title, ex.Message), true);
        }
    }

    /// <inheritdoc />
    protected override async Task<IReadOnlyList<IDiskItem>> ItemsAsync(IReadOnlyCollection<Guid> ids, Profile profile)
    {
        var documents = (await library.ListAsync(profile.Id, CancellationToken.None).ConfigureAwait(true)).Where(d => ids.Contains(d.Id)).ToList();
        return documents.Select(d => (IDiskItem)new DocumentDiskItem(d, profile.Name, library, d.Bytes,
            d.StoredFile.Length > 0 ? library.FileOf(d) : string.Empty)).ToList();
    }

    /// <inheritdoc />
    protected override async Task<string> RemoveManyAsync(IReadOnlyList<IDiskItem> items)
    {
        var result = await cleaner.RemoveAsync(items, CancellationToken.None).ConfigureAwait(true);
        logger.LogInformation("Research: {Count} fetched pages the user did not keep were taken away", result.Removed.Count);
        return result.Busy ? text["storage.busy"]
            : result.Failed.Count > 0 ? text.Format("storage.item_failed", result.Failed[0].Item.Name, result.Failed[0].Reason)
            : string.Empty;
    }
}
