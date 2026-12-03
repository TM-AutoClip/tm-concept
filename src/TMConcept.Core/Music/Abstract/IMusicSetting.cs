using System.Text.Json.Nodes;

namespace TMConcept.Core.Music;

/// <summary>
/// One setting a music model declares (music 1, 2 Dec 2026): its key (the script's argument <c>--key</c>, the field of a plan), the text keys of
/// its name and description, its unit, its recommended value and how a value is checked and passed on. Each kind of setting is a class of its
/// own (<see cref="INumberMusicSetting"/>, <see cref="IChoiceMusicSetting"/>, <see cref="IToggleMusicSetting"/>); a screen turns them into
/// rows through <see cref="Accept{T}"/>, never by asking for the kind.
/// </summary>
public interface IMusicSetting
{
    /// <summary>The key: the script argument's name without the dashes, or the field's name in a plan (<c>steps</c>, <c>guidance</c>, <c>ton</c>).</summary>
    string Key { get; }

    /// <summary>The text key of its name (<c>music.setting.&lt;name&gt;</c>); its description is the same key with <c>.tip</c>.</summary>
    string TextKey { get; }

    /// <summary>The text key of its unit (empty = none).</summary>
    string Unit { get; }

    /// <summary>The recommended value, as the model's own documentation gives it (invariant text).</summary>
    string Recommended { get; }

    /// <summary>A valid value from <paramref name="value"/>: the value itself when it fits, otherwise the nearest valid one or <see cref="Recommended"/>.</summary>
    string Normalize(string? value);

    /// <summary>The command-line arguments of <paramref name="value"/> (normalised first).</summary>
    IReadOnlyList<string> Arguments(string? value);

    /// <summary>The value as JSON (a number, a text or a flag; normalised first).</summary>
    JsonNode Json(string? value);

    /// <summary>Hands the setting to the visitor's method of its kind.</summary>
    T Accept<T>(IMusicSettingVisitor<T> visitor);
}
