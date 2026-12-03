namespace TMConcept.Core.Music;

/// <summary>
/// Where the music models' setting values are kept (music 1: the table <c>music_model_settings</c>, one row per model key; the storage writes
/// it through EF Core). Values only, never checked here (<see cref="IMusicModelSettings"/> checks them against the model's settings).
/// </summary>
public interface IMusicSettingRows
{
    /// <summary>The saved values of the model <paramref name="modelKey"/> ("provider/id"); null when nothing is saved.</summary>
    Task<IReadOnlyDictionary<string, string>?> GetAsync(string modelKey, CancellationToken cancellationToken);

    /// <summary>Saves the values of the model <paramref name="modelKey"/> (replaces what was there).</summary>
    Task SaveAsync(string modelKey, IReadOnlyDictionary<string, string> values, CancellationToken cancellationToken);
}
