using TMConcept.Core.Documents;

namespace TMConcept.Desktop.Documents;

/// <summary>
/// The meaning search (<see cref="IDocumentIndexing"/>): a stop and the known failures of making the vectors (the model's files, the
/// database) are said, nothing else is caught; a subclass installs, makes the vectors and says the lines.
/// </summary>
public abstract class DocumentIndexingBase : IDocumentIndexing
{
    /// <inheritdoc />
    public abstract Task<(bool Ready, string Reason)> InstallAsync();

    /// <inheritdoc />
    public async Task<(string Line, bool Error)> IndexAsync(IProgress<DocumentProgress> progress, CancellationToken cancellationToken)
    {
        try
        {
            return (Made(await EmbedAsync(progress, cancellationToken).ConfigureAwait(true)), false);
        }
        catch (OperationCanceledException)
        {
            return (Stopped(), false);
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException or InvalidDataException or UnauthorizedAccessException)
        {
            return (Failed(ex), true);
        }
    }

    /// <summary>Makes the missing vectors; how many were made.</summary>
    protected abstract Task<int> EmbedAsync(IProgress<DocumentProgress> progress, CancellationToken cancellationToken);

    /// <summary>The line of <paramref name="made"/> vectors made.</summary>
    protected abstract string Made(int made);

    /// <summary>The line of a stop.</summary>
    protected abstract string Stopped();

    /// <summary>The line of a failure (logged).</summary>
    protected abstract string Failed(Exception error);
}
