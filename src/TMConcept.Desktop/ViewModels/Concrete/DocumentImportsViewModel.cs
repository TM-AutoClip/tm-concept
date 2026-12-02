using Microsoft.Extensions.Logging;
using TMConcept.Core.Documents;
using TMConcept.Core.Models;
using TMConcept.Desktop.Documents;
using TMConcept.Desktop.Localization;

namespace TMConcept.Desktop.ViewModels;

/// <inheritdoc cref="IDocumentImports" />
public sealed class DocumentImportsViewModel(IDocumentLibrary library, IDocumentLibraryText words, IAppText text, ILogger<DocumentImportsViewModel> logger)
    : DocumentImportsViewModelBase
{
    /// <inheritdoc />
    public override string? RangeProblem() =>
        Pending.FirstOrDefault(p => !p.RangeValid) is { } wrong ? text.Format("documents.import.fix_pages", wrong.Name) : null;

    /// <inheritdoc />
    protected override async Task<DocumentImportViewModel> LookAsync(string file)
    {
        var probe = await library.ProbeAsync(file, CancellationToken.None).ConfigureAwait(true);
        var row = new DocumentImportViewModel(file, probe, new FileInfo(file).Length);
        words.Describe(row);
        logger.LogInformation("A PDF waits to be added: {Pages} pages, {Without} of {Sampled} sampled pages without text", probe.Pages,
            probe.SampledWithoutText, probe.Sampled);
        return row;
    }

    /// <inheritdoc />
    protected override string Rejected(DocumentRejectedException error)
    {
        logger.LogWarning("A document was not added ({Code})", error.Code);
        return words.Reason(error);
    }

    /// <inheritdoc />
    protected override string Unreadable(Exception error)
    {
        logger.LogError(error, "A PDF could not be looked at");
        return error.Message;
    }

    /// <inheritdoc />
    protected override void Estimate(DocumentImportViewModel row, CatalogModel? model, long cardBytes) => words.Estimate(row, model, cardBytes);
}
