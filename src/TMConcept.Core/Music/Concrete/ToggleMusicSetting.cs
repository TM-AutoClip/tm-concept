using System.Text.Json.Nodes;

namespace TMConcept.Core.Music;

/// <summary>An on/off setting (music 1): <c>true</c> or <c>false</c>; on passes <c>--key</c>, off passes nothing.</summary>
public sealed class ToggleMusicSetting(string key, string textKey, bool recommended)
    : MusicSettingBase(key, textKey, string.Empty, recommended ? On : Off), IToggleMusicSetting
{
    private const string On = "true";
    private const string Off = "false";

    /// <inheritdoc />
    public bool IsOn(string? value) => Normalize(value) == On;

    /// <inheritdoc />
    public override string Normalize(string? value) => bool.TryParse(value, out var on) ? (on ? On : Off) : Recommended;

    /// <inheritdoc />
    public override IReadOnlyList<string> Arguments(string? value) => IsOn(value) ? ["--" + Key] : [];

    /// <inheritdoc />
    public override JsonNode Json(string? value) => JsonValue.Create(IsOn(value));

    /// <inheritdoc />
    public override T Accept<T>(IMusicSettingVisitor<T> visitor)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        return visitor.Toggle(this);
    }
}
