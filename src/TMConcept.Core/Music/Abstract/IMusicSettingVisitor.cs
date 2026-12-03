namespace TMConcept.Core.Music;

/// <summary>
/// Turns a setting into something of the caller's (music 1: the settings panel's rows): one method per kind of setting, so a screen never asks
/// a setting for its kind (<see cref="IMusicSetting.Accept{T}"/>). A new kind of setting adds a method here; a new model adds nothing.
/// </summary>
/// <typeparam name="T">What a setting becomes.</typeparam>
public interface IMusicSettingVisitor<out T>
{
    /// <summary>A number setting.</summary>
    T Number(INumberMusicSetting setting);

    /// <summary>A setting with a fixed list of values.</summary>
    T Choice(IChoiceMusicSetting setting);

    /// <summary>An on/off setting.</summary>
    T Toggle(IToggleMusicSetting setting);
}
