using TMConcept.Core.DiskSpace;

namespace TMConcept.Tests.Fakes;

/// <summary>A wipe that deletes nothing: it keeps the paths it was given and says nothing was deleted.</summary>
internal sealed class FakeKeepingWipe : IKeepingWipe
{
    public List<string> Asked { get; } = [];

    public Task<int> WipeAsync(string path, IReadOnlyCollection<string> keep, CancellationToken cancellationToken)
    {
        Asked.Add(path);
        return Task.FromResult(0);
    }
}
