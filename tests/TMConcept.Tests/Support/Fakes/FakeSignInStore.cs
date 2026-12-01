using TMConcept.Core.Keys;

namespace TMConcept.Tests.Fakes;

/// <summary>Sign-ins in memory (none at first: nobody is signed in).</summary>
internal sealed class FakeSignInStore : ISignInStore
{
    private readonly Dictionary<string, SignInRecord> _records = new(StringComparer.Ordinal);

    public Task<SignInRecord?> GetAsync(string provider, CancellationToken cancellationToken) =>
        Task.FromResult(_records.TryGetValue(provider, out var record) ? record : null);

    public Task SaveAsync(SignInRecord record, CancellationToken cancellationToken)
    {
        _records[record.Provider] = record;
        return Task.CompletedTask;
    }

    public Task DeleteAsync(string provider, CancellationToken cancellationToken)
    {
        _records.Remove(provider);
        return Task.CompletedTask;
    }
}
