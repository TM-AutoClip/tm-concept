using TMConcept.Core.Models;

namespace TMConcept.Tests.Fakes;

/// <summary>Account model lists in memory (none at first); <see cref="Set"/> replaces one and tells the catalog.</summary>
internal sealed class FakeAccountModelList : IAccountModelList
{
    private readonly Dictionary<string, IReadOnlyList<string>> _lists = new(StringComparer.Ordinal);

    public event EventHandler<string>? Changed;

    public IReadOnlyDictionary<string, IReadOnlyList<string>> Lists => new Dictionary<string, IReadOnlyList<string>>(_lists, StringComparer.Ordinal);

    public void Set(string provider, params string[] ids)
    {
        _lists[provider] = ids;
        Changed?.Invoke(this, provider);
    }
}
