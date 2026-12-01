using TMConcept.Core.Keys;

namespace TMConcept.Tests.Fakes;

/// <summary>API keys in memory (the ones given, or none).</summary>
internal sealed class FakeApiKeyStore(params ApiKey[] keys) : IApiKeyStore
{
    private readonly List<ApiKey> _keys = [.. keys];

    public Task<IReadOnlyList<ApiKey>> ListAsync(string? provider, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ApiKey>>([.. _keys.Where(k => provider is null || k.Provider == provider)]);

    public Task<ApiKey?> GetAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(_keys.FirstOrDefault(k => k.Id == id));

    public Task SaveAsync(ApiKey key, CancellationToken cancellationToken)
    {
        _keys.RemoveAll(k => k.Id == key.Id);
        _keys.Add(key);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        _keys.RemoveAll(k => k.Id == id);
        return Task.CompletedTask;
    }

    public Task MarkOkAsync(Guid id, DateTimeOffset atUtc, CancellationToken cancellationToken)
    {
        foreach (var key in _keys.Where(k => k.Id == id))
        {
            key.LastOkAtUtc = atUtc;
        }

        return Task.CompletedTask;
    }
}
