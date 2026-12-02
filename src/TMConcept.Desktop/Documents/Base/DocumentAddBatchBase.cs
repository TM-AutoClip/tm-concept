using TMConcept.Core.Documents;
using TMConcept.Core.Models;

namespace TMConcept.Desktop.Documents;

/// <summary>
/// The batch (<see cref="IDocumentAddBatch"/>): a refused document, a file or database failure and a text extraction model that is not ready
/// fail only their own add; a stop ends the batch; a subclass says each case (and logs it).
/// </summary>
public abstract class DocumentAddBatchBase : IDocumentAddBatch
{
    /// <inheritdoc />
    public async Task<(int Added, string Line, bool Failed)> RunAsync(IReadOnlyList<(string Name, DocumentAdd Add)> adds, Guid profile,
        IProgress<DocumentProgress> progress, IReadOnlyCollection<string> runNotes, bool countAdded, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(adds);
        ArgumentNullException.ThrowIfNull(runNotes);
        var added = 0;
        var failures = new List<string>();
        var notes = new List<string>();
        try
        {
            foreach (var (name, add) in adds)
            {
                try
                {
                    var result = await add(profile, progress, cancellationToken).ConfigureAwait(true);
                    added++;
                    notes.AddRange(Noted(result));
                }
                catch (DocumentRejectedException ex)
                {
                    failures.Add(name + ": " + Rejected(ex));
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
                {
                    failures.Add(name + ": " + Failed(ex));
                }
                catch (ModelNotReadyException ex)
                {
                    failures.Add(name + ": " + NotReady(ex));
                }
            }
        }
        catch (OperationCanceledException)
        {
            notes.Add(Stopped());
        }

        var line = string.Join("\n", new[] { added > 0 && countAdded ? Added(added) : string.Empty }.Concat(notes).Concat(runNotes).Concat(failures)
            .Where(l => l.Length > 0));
        return (added, line, failures.Count > 0);
    }

    /// <summary>"3 documents added".</summary>
    protected abstract string Added(int count);

    /// <summary>The notes of an added document (no text found, no meaning-search vectors).</summary>
    protected abstract IEnumerable<string> Noted(DocumentAddResult result);

    /// <summary>Why a document was refused.</summary>
    protected abstract string Rejected(DocumentRejectedException error);

    /// <summary>Why a file or database step failed.</summary>
    protected abstract string Failed(Exception error);

    /// <summary>Why the text extraction model could not read.</summary>
    protected abstract string NotReady(ModelNotReadyException error);

    /// <summary>The note of a stopped batch.</summary>
    protected abstract string Stopped();
}
