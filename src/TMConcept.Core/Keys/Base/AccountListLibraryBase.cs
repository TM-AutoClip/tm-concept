using TMConcept.Core.Providers;

namespace TMConcept.Core.Keys;

/// <summary>
/// The shared body of a list read from the user's account at a provider (plan 0.1.96: was inside the account voice library; the account
/// models needed the same): the saved lists are read once per run, a refresh reads the provider with its key (the last that passed its test,
/// else the first) one provider at a time and saves what it read; a failure keeps what was there and says why. The providers that list one
/// are the kind's sources (<see cref="IAccountListSource{TItem}"/>); a subclass says where the lists are saved and what its log lines say.
/// </summary>
/// <typeparam name="TItem">One item of a list (a voice, a model id).</typeparam>
/// <typeparam name="TResult">The outcome of a refresh as the subclass's contract gives it.</typeparam>
public abstract class AccountListLibraryBase<TItem, TResult>(IEnumerable<IAccountListSource<TItem>> sources, IApiKeyStore keys, TimeProvider clock)
    : IAccountListLibrary
{
    private readonly IReadOnlyList<IAccountListSource<TItem>> _sources = sources.ToList();
    private readonly Dictionary<string, IReadOnlyList<TItem>> _lists = new(StringComparer.Ordinal);
    private readonly Dictionary<string, DateTimeOffset> _tried = new(StringComparer.Ordinal);
    private readonly Lock _gate = new();

    // Never disposed (both): without AvailableWaitHandle they hold nothing unmanaged (the library lives as long as the app).
    private readonly SemaphoreSlim _reading = new(1, 1);
    private readonly SemaphoreSlim _loading = new(1, 1);
    private volatile bool _loaded;

    /// <summary>Raised (on any thread) with the provider code when its list changed.</summary>
    public event EventHandler<string>? Changed;

    /// <summary>The clock of the reads.</summary>
    protected TimeProvider Clock { get; } = clock;

    /// <summary>The providers that list items of the account (one per source).</summary>
    protected IReadOnlyCollection<string> Providers => [.. _sources.Select(s => s.Provider)];

    /// <inheritdoc />
    public bool Supports(string provider) => Providers.Contains(provider, StringComparer.Ordinal);

    /// <summary>The lists as last read, per provider (a copy).</summary>
    protected IReadOnlyDictionary<string, IReadOnlyList<TItem>> Snapshot()
    {
        lock (_gate)
        {
            return new Dictionary<string, IReadOnlyList<TItem>>(_lists, StringComparer.Ordinal);
        }
    }

    /// <summary>The list of <paramref name="provider"/> as last read (empty before <see cref="LoadAsync"/> or without a list).</summary>
    protected IReadOnlyList<TItem> ListOf(string provider)
    {
        lock (_gate)
        {
            return _lists.TryGetValue(provider, out var list) ? list : [];
        }
    }

    /// <summary>When <paramref name="provider"/> was last read in this run (null: never).</summary>
    protected DateTimeOffset? TriedAt(string provider)
    {
        lock (_gate)
        {
            return _tried.TryGetValue(provider, out var at) ? at : null;
        }
    }

    /// <inheritdoc />
    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        if (_loaded)
        {
            return;
        }

        await _loading.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_loaded)
            {
                return;
            }

            foreach (var provider in Providers)
            {
                // A list read from the account meanwhile is newer than the saved one.
                if (await ReadSavedAsync(provider, cancellationToken).ConfigureAwait(false) is { } saved && ListOf(provider).Count == 0)
                {
                    Set(provider, saved);
                }
            }

            _loaded = true;
        }
        finally
        {
            _loading.Release();
        }
    }

    /// <summary>
    /// Reads the list of <paramref name="provider"/> with its key and saves it. Never throws for a provider failure: the result says why and
    /// the list stays as it was.
    /// </summary>
    public async Task<TResult> RefreshAsync(string provider, CancellationToken cancellationToken)
    {
        if (!Supports(provider))
        {
            return Outcome(false, 0, "provider", false);
        }

        await _reading.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            lock (_gate)
            {
                _tried[provider] = Clock.GetUtcNow();
            }

            var all = await keys.ListAsync(provider, cancellationToken).ConfigureAwait(false);
            var key = all.Where(k => k.LastOkAtUtc is not null).MaxBy(k => k.LastOkAtUtc) ?? all.FirstOrDefault();
            if (key is null)
            {
                LogNoKey(provider);
                return Outcome(false, 0, "key", ListOf(provider).Count > 0);
            }

            IReadOnlyList<TItem> items;
            try
            {
                items = await _sources.First(s => s.Provider == provider).FetchAsync(key, cancellationToken).ConfigureAwait(false);
            }
            catch (ProviderException ex)
            {
                var kept = ListOf(provider).Count > 0;
                LogFailed(provider, ex.Code, kept);
                return Outcome(false, 0, ex.Code, kept);
            }

            await SaveAsync(provider, items, cancellationToken).ConfigureAwait(false);
            Set(provider, items);
            LogRead(provider, items.Count);
            return Outcome(true, items.Count, "ok", true);
        }
        finally
        {
            _reading.Release();
        }
    }

    /// <inheritdoc />
    public Task ReadAgainAsync(string provider, CancellationToken cancellationToken) => RefreshAsync(provider, cancellationToken);

    /// <summary>The saved list of <paramref name="provider"/>; null when none was saved.</summary>
    protected abstract Task<IReadOnlyList<TItem>?> ReadSavedAsync(string provider, CancellationToken cancellationToken);

    /// <summary>Replaces the saved list of <paramref name="provider"/>.</summary>
    protected abstract Task SaveAsync(string provider, IReadOnlyList<TItem> items, CancellationToken cancellationToken);

    /// <summary>
    /// The result of a refresh; <paramref name="kept"/>: a list of the provider is offered after it (the one just read, or on a failure the
    /// last one read before; false: only what the app has built in).
    /// </summary>
    protected abstract TResult Outcome(bool ok, int count, string code, bool kept);

    /// <summary>Logs that <paramref name="provider"/> has no key, so nothing was read.</summary>
    protected abstract void LogNoKey(string provider);

    /// <summary>Logs (as a warning: it reaches the activity panel) that the read failed with <paramref name="code"/>.</summary>
    protected abstract void LogFailed(string provider, string code, bool keptSaved);

    /// <summary>Logs a list of <paramref name="count"/> items read.</summary>
    protected abstract void LogRead(string provider, int count);

    private void Set(string provider, IReadOnlyList<TItem> items)
    {
        lock (_gate)
        {
            _lists[provider] = items;
        }

        Changed?.Invoke(this, provider);
    }
}
