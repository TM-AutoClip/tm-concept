using Microsoft.Extensions.Logging;

namespace TMConcept.Core.Concepts;

/// <summary>
/// <see cref="IConceptBoard"/>: one list per profile read once (every status, without the text) and the concepts by id, under one lock (a
/// write the board hears of comes on the thread pool). A change made through the board marks its concepts as pending until its own write
/// ended, so the store's notice of that write (or of an older one) never undoes what the screen shows meanwhile. A concept's text is
/// kept once a page or the store gave it (the text the detail panel shows is not read twice; a saved edit updates it), and a deleted
/// profile's list leaves memory (0.1.82 review).
/// </summary>
public abstract class ConceptBoardBase : IConceptBoard
{
    // How often a profile's list is read at most while writes come in during the read.
    private const int ReadTries = 3;

    private static readonly ConceptStatus[] AllStatuses = Enum.GetValues<ConceptStatus>();

    private readonly IConceptStore _store;
    private readonly TimeProvider _clock;
    private readonly ILogger _logger;
    private readonly Lock _gate = new();
    private readonly Dictionary<Guid, List<Concept>> _loaded = [];
    private readonly Dictionary<Guid, Task<List<Concept>>> _loading = [];
    private readonly Dictionary<Guid, Concept> _byId = [];
    private readonly Dictionary<Guid, int> _pending = [];

    private long _writes;

    /// <summary>Listens to the store's writes.</summary>
    protected ConceptBoardBase(IConceptStore store, IConceptWriteNotice notice, TimeProvider clock, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(notice);
        _store = store;
        _clock = clock;
        _logger = logger;
        notice.Added += (_, concepts) => Raise(Added(concepts));
        notice.StatusWritten += (_, write) => Raise(Heard(write));
        notice.TextWritten += (_, write) => Raise(Retitled(write));
        notice.Deleted += (_, ids) => Raise(Removed(ids));
        notice.ProfileDeleted += (_, profileId) => Forget(profileId);
    }

    /// <inheritdoc />
    public event EventHandler<ConceptChange>? Changed;

    /// <inheritdoc />
    public async Task<IReadOnlyList<Concept>> ListAsync(Guid profileId, IReadOnlyCollection<ConceptStatus> statuses, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(statuses);
        var all = await LoadAsync(profileId).WaitAsync(cancellationToken).ConfigureAwait(false);
        lock (_gate)
        {
            return all.Where(c => statuses.Contains(c.Status)).OrderByDescending(c => c.Number).ToList();
        }
    }

    /// <inheritdoc />
    public async Task<int> CountAsync(Guid profileId, ConceptStatus status, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            if (_loaded.TryGetValue(profileId, out var all))
            {
                return all.Count(c => c.Status == status);
            }
        }

        return await _store.CountAsync(profileId, status, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public ConceptEdit Apply(IReadOnlyCollection<Guid> ids, ConceptStatus status, object source) => Apply(ids, status, TrashReason.None, source);

    /// <inheritdoc />
    public Task WriteAsync(ConceptEdit edit, CancellationToken cancellationToken) =>
        CommitAsync(edit, token => _store.SetStatusAsync(edit.Ids, edit.Status, token), cancellationToken);

    /// <inheritdoc />
    public void Undo(ConceptEdit edit) => Raise(Back(edit));

    /// <inheritdoc />
    public Task SetStatusAsync(IReadOnlyCollection<Guid> ids, ConceptStatus status, object source, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(ids);
        return CommitAsync(Apply(ids, status, TrashReason.None, source), token => _store.SetStatusAsync(ids, status, token), cancellationToken);
    }

    /// <inheritdoc />
    public Task TrashAsync(IReadOnlyCollection<Guid> ids, TrashReason reason, object source, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(ids);
        return CommitAsync(Apply(ids, ConceptStatus.Trashed, reason, source), token => _store.TrashAsync(ids, reason, token), cancellationToken);
    }

    private ConceptEdit Apply(IReadOnlyCollection<Guid> ids, ConceptStatus status, TrashReason reason, object source)
    {
        ArgumentNullException.ThrowIfNull(ids);
        ArgumentNullException.ThrowIfNull(source);
        var changes = new List<ConceptChange>();
        var before = new List<ConceptPrior>();
        var edit = new ConceptEdit([.. ids], status, changes, before);
        lock (_gate)
        {
            foreach (var id in edit.Ids)
            {
                _pending[id] = _pending.GetValueOrDefault(id) + 1;
                if (_byId.TryGetValue(id, out var concept) && concept.Status != status)
                {
                    var change = new ConceptChange(id, concept.ProfileId, concept.Status, status, source);
                    changes.Add(change);
                    before.Add(new ConceptPrior(concept.TrashReason, concept.DecidedAtUtc));
                    Set(concept, status, reason);
                }
            }
        }

        Raise(changes);
        return edit;
    }

    private async Task CommitAsync(ConceptEdit edit, Func<CancellationToken, Task> write, CancellationToken cancellationToken)
    {
        try
        {
            await write(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            // A locked or full disk, a cancel: memory goes back to what is saved and the pages are told; the caller says why.
            _logger.LogWarning("A concept change to {Status} was not written ({Error}); the board shows the saved status again", edit.Status, ex.GetType().Name);
            Undo(edit);
            throw;
        }

        lock (_gate)
        {
            Release(edit);
        }
    }

    private List<ConceptChange> Back(ConceptEdit edit)
    {
        var back = new List<ConceptChange>();
        lock (_gate)
        {
            try
            {
                for (var i = 0; i < edit.Changes.Count; i++)
                {
                    // Put back only what this change set (a later change on the same concept stays).
                    var change = edit.Changes[i];
                    if (_byId.TryGetValue(change.Id, out var concept) && change.Old is { } old && concept.Status == change.New)
                    {
                        concept.Status = old;
                        (concept.TrashReason, concept.DecidedAtUtc) = (edit.Before[i].Reason, edit.Before[i].DecidedAtUtc);
                        back.Add(change with { Old = change.New, New = old });
                    }
                }
            }
            finally
            {
                // Whatever happens above, the concepts are no longer pending: the store's later notices reach them again.
                Release(edit);
            }
        }

        return back;
    }

    private void Release(ConceptEdit edit)
    {
        foreach (var id in edit.Ids)
        {
            var left = _pending.GetValueOrDefault(id) - 1;
            if (left <= 0)
            {
                _pending.Remove(id);
            }
            else
            {
                _pending[id] = left;
            }
        }
    }

    // The store's rules: approved or trashed = decided now; back to new = undecided; any other status keeps its decision time.
    private void Set(Concept concept, ConceptStatus status, TrashReason reason)
    {
        concept.Status = status;
        concept.TrashReason = reason;
        if (status is ConceptStatus.Approved or ConceptStatus.Trashed)
        {
            concept.DecidedAtUtc = _clock.GetUtcNow();
        }
        else if (status == ConceptStatus.New)
        {
            concept.DecidedAtUtc = null;
        }
    }

    private Task<List<Concept>> LoadAsync(Guid profileId)
    {
        lock (_gate)
        {
            if (_loaded.TryGetValue(profileId, out var all))
            {
                return Task.FromResult(all);
            }

            if (!_loading.TryGetValue(profileId, out var load) || load.IsFaulted || load.IsCanceled)
            {
                load = ReadAsync(profileId);
                _loading[profileId] = load;
            }

            return load;
        }
    }

    // Read again when a write was heard during the read (at most ReadTries times), so the list holds it.
    private async Task<List<Concept>> ReadAsync(Guid profileId)
    {
        for (var tries = 1; ; tries++)
        {
            var seen = Interlocked.Read(ref _writes);
            var read = await _store.ListAsync(profileId, AllStatuses, false, CancellationToken.None).ConfigureAwait(false);
            lock (_gate)
            {
                if (seen != _writes && tries < ReadTries)
                {
                    continue;
                }

                var all = new List<Concept>(read.Count);
                foreach (var concept in read)
                {
                    all.Add(_byId.TryGetValue(concept.Id, out var known) ? known : _byId[concept.Id] = concept);
                }

                _loaded[profileId] = all;
                _loading.Remove(profileId);
                return all;
            }
        }
    }

    private List<ConceptChange> Added(IReadOnlyList<Concept> concepts)
    {
        var changes = new List<ConceptChange>();
        lock (_gate)
        {
            _writes++;
            foreach (var concept in concepts)
            {
                if (_loaded.TryGetValue(concept.ProfileId, out var all) && _byId.TryAdd(concept.Id, concept))
                {
                    all.Add(concept);
                    changes.Add(new ConceptChange(concept.Id, concept.ProfileId, null, concept.Status, null));
                }
            }
        }

        return changes;
    }

    private List<ConceptChange> Heard(ConceptStatusWrite write)
    {
        var changes = new List<ConceptChange>();
        lock (_gate)
        {
            _writes++;
            foreach (var id in write.Ids.Where(i => !_pending.ContainsKey(i)))
            {
                if (_byId.TryGetValue(id, out var concept) && concept.Status != write.Status)
                {
                    changes.Add(new ConceptChange(id, concept.ProfileId, concept.Status, write.Status, null));
                    Set(concept, write.Status, write.Reason);
                }
            }
        }

        return changes;
    }

    private List<ConceptChange> Retitled(ConceptTextWrite write)
    {
        lock (_gate)
        {
            _writes++;
            if (!_byId.TryGetValue(write.Id, out var concept))
            {
                return [];
            }

            concept.Content = write.Content;
            if (write.Title is not { } title || write.Summary is not { } summary
                || (string.Equals(concept.Title, title, StringComparison.Ordinal) && string.Equals(concept.Summary, summary, StringComparison.Ordinal)))
            {
                return [];
            }

            concept.Title = title;
            concept.Summary = summary;
            return [new ConceptChange(concept.Id, concept.ProfileId, concept.Status, concept.Status, null)];
        }
    }

    // A deleted profile's concepts went with it (the database removes them): its list and its concepts leave memory.
    private void Forget(Guid profileId)
    {
        lock (_gate)
        {
            _writes++;
            _loading.Remove(profileId);
            if (_loaded.Remove(profileId, out var all))
            {
                foreach (var concept in all)
                {
                    _byId.Remove(concept.Id);
                    _pending.Remove(concept.Id);
                }
            }
        }
    }

    private List<ConceptChange> Removed(IReadOnlyCollection<Guid> ids)
    {
        var changes = new List<ConceptChange>();
        lock (_gate)
        {
            _writes++;
            foreach (var id in ids)
            {
                // Only a trashed concept is deleted for good (the store leaves the others).
                if (_byId.TryGetValue(id, out var concept) && concept.Status == ConceptStatus.Trashed)
                {
                    _byId.Remove(id);
                    _loaded.GetValueOrDefault(concept.ProfileId)?.Remove(concept);
                    changes.Add(new ConceptChange(id, concept.ProfileId, ConceptStatus.Trashed, null, null));
                }
            }
        }

        return changes;
    }

    private void Raise(List<ConceptChange> changes)
    {
        foreach (var change in changes)
        {
            Changed?.Invoke(change.Source ?? this, change);
        }
    }
}
