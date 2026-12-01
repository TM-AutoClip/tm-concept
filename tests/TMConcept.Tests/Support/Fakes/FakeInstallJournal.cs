using TMConcept.Core.Components;

namespace TMConcept.Tests.Fakes;

/// <summary>The install journal in memory: begun codes stay unfinished until they are finished.</summary>
internal sealed class FakeInstallJournal : IInstallJournal
{
    private readonly List<string> _unfinished = [];

    public IReadOnlyList<string> Unfinished() => [.. _unfinished];

    public void Begin(IEnumerable<string> codes)
    {
        foreach (var code in codes.Where(c => !_unfinished.Contains(c)))
        {
            _unfinished.Add(code);
        }
    }

    public void Finished(string code) => _unfinished.Remove(code);
}
