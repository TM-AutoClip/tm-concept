using Microsoft.Extensions.Logging;
using TMConcept.Core.Models;
using TMConcept.Desktop.Dialogs;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Documents;

/// <inheritdoc cref="IMissingPageReads" />
public sealed class MissingPageReads(IDocumentLibraryText words, IConfirmDialog confirm, IAppText text, ILogger<MissingPageReads> logger) : MissingPageReadsBase
{
    /// <inheritdoc />
    protected override void Skipped(int pages) =>
        logger.LogInformation("{Pages} pages are still to read; the engine's install was declined in this run, so they are not read before the run", pages);

    /// <inheritdoc />
    protected override async Task<bool> AskAsync(CatalogModel model, IReadOnlyList<DocumentRowViewModel> rows, long cardBytes)
    {
        var pages = rows.Sum(r => r.MissingCount);
        var estimate = words.Extraction(model, pages, cardBytes);
        var answer = await confirm.AskAsync(text["documents.pages.online.title"], text.Format("documents.pages.online.message", pages, rows.Count, model.Name, estimate),
            text["documents.pages.online.confirm"], danger: false, cancelText: text["documents.pages.online.skip"]).ConfigureAwait(true);
        return answer.Confirmed;
    }
}
