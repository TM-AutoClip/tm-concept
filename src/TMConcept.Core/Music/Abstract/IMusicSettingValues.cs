namespace TMConcept.Core.Music;

/// <summary>The read side of <see cref="MusicSettingValues"/> (music 1): a model's setting values by key.</summary>
public interface IMusicSettingValues
{
    /// <summary>The values as they were set (invariant text by setting key; a missing key = the recommended value).</summary>
    IReadOnlyDictionary<string, string> Values { get; }

    /// <summary>The value of <paramref name="setting"/>: the set one when valid, otherwise its recommended value (always normalised).</summary>
    string Of(IMusicSetting setting);
}
