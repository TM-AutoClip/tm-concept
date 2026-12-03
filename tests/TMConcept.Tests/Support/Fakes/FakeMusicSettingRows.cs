using TMConcept.Core.Music;

namespace TMConcept.Tests.Fakes;

/// <summary>The music models' saved setting values in memory (music 1; nothing saved at first).</summary>
internal sealed class FakeMusicSettingRows : IMusicSettingRows
{
    /// <summary>The saved values by model key.</summary>
    public Dictionary<string, IReadOnlyDictionary<string, string>> Saved { get; } = new(StringComparer.Ordinal);

    /// <inheritdoc />
    public Task<IReadOnlyDictionary<string, string>?> GetAsync(string modelKey, CancellationToken cancellationToken) =>
        Task.FromResult(Saved.TryGetValue(modelKey, out var values) ? values : null);

    /// <inheritdoc />
    public Task SaveAsync(string modelKey, IReadOnlyDictionary<string, string> values, CancellationToken cancellationToken)
    {
        Saved[modelKey] = new Dictionary<string, string>(values, StringComparer.Ordinal);
        return Task.CompletedTask;
    }
}
