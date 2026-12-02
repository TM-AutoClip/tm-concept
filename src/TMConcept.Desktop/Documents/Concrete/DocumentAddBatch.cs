using Microsoft.Extensions.Logging;
using TMConcept.Core.Documents;
using TMConcept.Core.Models;
using TMConcept.Desktop.Localization;

namespace TMConcept.Desktop.Documents;

/// <inheritdoc cref="IDocumentAddBatch" />
public sealed class DocumentAddBatch(IDocumentLibraryText words, IAppText text, ILogger<DocumentAddBatch> logger) : DocumentAddBatchBase
{
    /// <inheritdoc />
    protected override IEnumerable<string> Noted(DocumentAddResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        if (result.Document.Status == DocumentStatus.NoText)
        {
            yield return text.Format("documents.added_no_text", result.Document.Title);
        }

        if (result.EmbeddingError.Length > 0)
        {
            yield return text.Format("documents.index_failed", result.EmbeddingError);
        }
    }

    /// <inheritdoc />
    protected override string Rejected(DocumentRejectedException error)
    {
        logger.LogWarning("A document was not added ({Code})", error.Code);
        return words.Reason(error);
    }

    /// <inheritdoc />
    protected override string Failed(Exception error)
    {
        logger.LogError(error, "A document could not be added");
        return error.Message;
    }

    /// <inheritdoc />
    protected override string NotReady(ModelNotReadyException error)
    {
        logger.LogWarning("The text extraction model is not ready: {Missing}", error.MissingName);
        return text["documents.import.extract.none"];
    }

    /// <inheritdoc />
    protected override string Stopped() => text["documents.add_canceled"];

    /// <inheritdoc />
    protected override string Added(int count) => text.Format("documents.added", count);
}
