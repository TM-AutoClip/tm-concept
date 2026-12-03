namespace TMConcept.Core.Music;

/// <summary>An on/off setting (music 1): a check box; on passes <c>--key</c>, off passes nothing.</summary>
public interface IToggleMusicSetting : IMusicSetting
{
    /// <summary>Whether <paramref name="value"/> is on (normalised first).</summary>
    bool IsOn(string? value);
}
