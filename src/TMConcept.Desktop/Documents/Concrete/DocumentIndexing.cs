using Microsoft.Extensions.Logging;
using TMConcept.Core.Documents;
using TMConcept.Desktop.Components;
using TMConcept.Desktop.Localization;

namespace TMConcept.Desktop.Documents;

/// <inheritdoc cref="IDocumentIndexing" />
public sealed class DocumentIndexing(IDocumentLibrary library, IComponentInstallFlow installs, IAppText text, ILogger<DocumentIndexing> logger) : DocumentIndexingBase
{
    /// <inheritdoc />
    public override async Task<(bool Ready, string Reason)> InstallAsync()
    {
        var outcome = await installs.EnsureAsync([library.Embedder.ComponentCode], "install.purpose.documents", null, CancellationToken.None).ConfigureAwait(true);
        return (outcome.Ready, outcome.Reason);
    }

    /// <inheritdoc />
    protected override Task<int> EmbedAsync(IProgress<DocumentProgress> progress, CancellationToken cancellationToken) =>
        library.EmbedMissingAsync(progress, cancellationToken);

    /// <inheritdoc />
    protected override string Made(int made) => text.Format("documents.indexed", made);

    /// <inheritdoc />
    protected override string Stopped() => text["documents.index_canceled"];

    /// <inheritdoc />
    protected override string Failed(Exception error)
    {
        logger.LogError(error, "The documents' meaning-search vectors could not be made");
        return text.Format("documents.index_failed", error.Message);
    }
}
