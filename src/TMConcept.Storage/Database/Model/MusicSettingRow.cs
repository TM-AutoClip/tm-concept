namespace TMConcept.Storage.Database;

/// <summary>
/// One music model's setting values as stored (<c>music_model_settings</c>, music 1, 2 Dec 2026): the model's key ("provider/id") and its
/// values as one JSON object of invariant texts by setting key, so a setting a model adds later needs no schema step. Kept with the settings
/// part of a backup.
/// </summary>
public sealed class MusicSettingRow : IEntity
{
    /// <summary>The model's key ("provider/id").</summary>
    public string ModelKey { get; set; } = string.Empty;

    /// <summary>The values as JSON.</summary>
    public string Json { get; set; } = string.Empty;
}
