using TMConcept.Core.Music;

namespace TMConcept.Tests.Fakes;

/// <summary>Passes every music progress report on at once, on the caller's thread (music 1; <see cref="Progress{T}"/> posts them later).</summary>
internal sealed class FakeSyncProgress(Action<MusicProgress> report) : IProgress<MusicProgress>
{
    /// <inheritdoc />
    public void Report(MusicProgress value) => report(value);
}
