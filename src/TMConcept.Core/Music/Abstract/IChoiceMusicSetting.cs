namespace TMConcept.Core.Music;

/// <summary>A setting with a fixed list of values (music 1): a drop-down.</summary>
public interface IChoiceMusicSetting : IMusicSetting
{
    /// <summary>The values in the order they are shown.</summary>
    IReadOnlyList<IMusicSettingOption> Options { get; }
}
