using System.Text.Json.Nodes;

namespace TMConcept.Core.Music;

/// <summary>
/// The common part of every music model setting (music 1): its key, texts, unit and recommended value; a value goes to a script as
/// <c>--key value</c> (a kind passes it its own way by overriding <see cref="Arguments"/>).
/// </summary>
public abstract class MusicSettingBase : IMusicSetting
{
    /// <summary>Over the setting's key, the text key of its name, its unit's text key and its recommended value.</summary>
    protected MusicSettingBase(string key, string textKey, string unit, string recommended)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentException.ThrowIfNullOrWhiteSpace(textKey);
        ArgumentNullException.ThrowIfNull(unit);
        ArgumentNullException.ThrowIfNull(recommended);
        Key = key;
        TextKey = textKey;
        Unit = unit;
        Recommended = recommended;
    }

    /// <inheritdoc />
    public string Key { get; }

    /// <inheritdoc />
    public string TextKey { get; }

    /// <inheritdoc />
    public string Unit { get; }

    /// <inheritdoc />
    public string Recommended { get; }

    /// <inheritdoc />
    public abstract string Normalize(string? value);

    /// <inheritdoc />
    public virtual IReadOnlyList<string> Arguments(string? value) => ["--" + Key, Normalize(value)];

    /// <inheritdoc />
    public abstract JsonNode Json(string? value);

    /// <inheritdoc />
    public abstract T Accept<T>(IMusicSettingVisitor<T> visitor);
}
