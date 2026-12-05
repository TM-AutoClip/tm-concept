using TMConcept.Core.Concepts;
using TMConcept.Core.Duplicates;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// The real concept store for the screen-first tests (0.1.80): counts the lists of each status and the single reads, and can hold an
/// approval's write (<see cref="ApprovalGate"/>) or make it fail (<see cref="ApprovalFailure"/>), and can make the history read fail (<see cref="HistoryFailure"/>).
/// </summary>
internal sealed class WatchedConceptStore(IConceptStore inner) : IConceptStore
{
    private readonly Dictionary<ConceptStatus, int> _lists = [];

    /// <summary>When set, an approval's write waits for it.</summary>
    public TaskCompletionSource? ApprovalGate { get; set; }

    /// <summary>When set, an approval's write throws it (nothing is written).</summary>
    public Exception? ApprovalFailure { get; set; }

    /// <summary>When set, a read of the profile's concept history (the look-alike check) throws it.</summary>
    public Exception? HistoryFailure { get; set; }

    public int Gets { get; set; }

    public int Lists(ConceptStatus status)
    {
        lock (_lists)
        {
            return _lists.GetValueOrDefault(status);
        }
    }

    public void Reset()
    {
        lock (_lists)
        {
            _lists.Clear();
        }

        Gets = 0;
    }

    public Task<IReadOnlyList<Concept>> ListAsync(Guid profileId, IReadOnlyCollection<ConceptStatus> statuses, bool withContent,
        CancellationToken cancellationToken)
    {
        lock (_lists)
        {
            foreach (var status in statuses)
            {
                _lists[status] = _lists.GetValueOrDefault(status) + 1;
            }
        }

        return inner.ListAsync(profileId, statuses, withContent, cancellationToken);
    }

    public Task<Concept?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        Gets++;
        return inner.GetAsync(id, cancellationToken);
    }

    public Task<IReadOnlyList<DuplicateSubject>> HistoryAsync(Guid profileId, TMConcept.Core.Profiles.VideoFormat format, CancellationToken cancellationToken) =>
        HistoryFailure is { } failure ? Task.FromException<IReadOnlyList<DuplicateSubject>>(failure) : inner.HistoryAsync(profileId, format, cancellationToken);

    public Task AddAsync(IReadOnlyList<Concept> concepts, CancellationToken cancellationToken) => inner.AddAsync(concepts, cancellationToken);

    public Task UpdateContentAsync(Guid id, string content, CancellationToken cancellationToken) =>
        inner.UpdateContentAsync(id, content, cancellationToken);

    public Task UpdateTextAsync(Guid id, string title, string summary, string content, CancellationToken cancellationToken) =>
        inner.UpdateTextAsync(id, title, summary, content, cancellationToken);

    public async Task SetStatusAsync(IReadOnlyCollection<Guid> ids, ConceptStatus status, CancellationToken cancellationToken)
    {
        if (status == ConceptStatus.Approved)
        {
            if (ApprovalGate is { } gate)
            {
                await gate.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
            }

            if (ApprovalFailure is { } failure)
            {
                throw failure;
            }
        }

        await inner.SetStatusAsync(ids, status, cancellationToken).ConfigureAwait(false);
    }

    public Task TrashAsync(IReadOnlyCollection<Guid> ids, TrashReason reason, CancellationToken cancellationToken) =>
        inner.TrashAsync(ids, reason, cancellationToken);

    public Task<int> DeletePermanentlyAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken) =>
        inner.DeletePermanentlyAsync(ids, cancellationToken);

    public Task<int> CountAsync(Guid profileId, ConceptStatus status, CancellationToken cancellationToken) =>
        inner.CountAsync(profileId, status, cancellationToken);
}
