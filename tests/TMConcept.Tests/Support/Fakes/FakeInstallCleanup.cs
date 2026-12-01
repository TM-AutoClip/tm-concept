using TMConcept.Core.Components;

namespace TMConcept.Tests.Fakes;

/// <summary>Counts its runs; throws an <see cref="IOException"/> when <see cref="Throw"/> is set.</summary>
internal sealed class FakeInstallCleanup : IInstallCleanup
{
    public int Runs { get; private set; }

    public bool Throw { get; init; }

    public Task<bool> CleanAsync(CancellationToken cancellationToken)
    {
        Runs++;
        return Throw ? throw new IOException("the cache is in use") : Task.FromResult(true);
    }
}
