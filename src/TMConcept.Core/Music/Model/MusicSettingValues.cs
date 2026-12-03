namespace TMConcept.Core.Music;

/// <summary>
/// A model's setting values by key (music 1): what the music page's panel holds, what is saved per model and what a generation request
/// carries. A missing or invalid value reads as the setting's recommended one (<see cref="Of"/>), so an empty set means "the recommended values".
/// </summary>
/// <param name="Values">The values as set (invariant text by setting key).</param>
public sealed record MusicSettingValues(IReadOnlyDictionary<string, string> Values) : IMusicSettingValues
{
    /// <summary>No value set: every setting reads its recommended value.</summary>
    public static MusicSettingValues Recommended { get; } = new(new Dictionary<string, string>(StringComparer.Ordinal));

    /// <inheritdoc />
    public string Of(IMusicSetting setting)
    {
        ArgumentNullException.ThrowIfNull(setting);
        return setting.Normalize(Values.TryGetValue(setting.Key, out var value) ? value : null);
    }

    /// <summary>The values of <paramref name="settings"/> only, each normalised (what is saved and passed on).</summary>
    public static MusicSettingValues For(IReadOnlyList<IMusicSetting> settings, IMusicSettingValues values)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(values);
        return new MusicSettingValues(settings.ToDictionary(s => s.Key, values.Of, StringComparer.Ordinal));
    }
}
