using System.Text.Json.Nodes;

namespace TMConcept.Core.Music;

/// <summary>A setting with a fixed list of values (music 1): a value not in the list becomes the recommended one; passed as text.</summary>
public sealed class ChoiceMusicSetting : MusicSettingBase, IChoiceMusicSetting
{
    /// <summary>A choice setting; <paramref name="recommended"/> must be one of <paramref name="options"/> (a declaration mistake is an error at once).</summary>
    public ChoiceMusicSetting(string key, string textKey, string recommended, IReadOnlyList<IMusicSettingOption> options)
        : base(key, textKey, string.Empty, recommended)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.Count == 0 || !options.Any(o => o.Value == recommended) || options.Select(o => o.Value).Distinct(StringComparer.Ordinal).Count() != options.Count)
        {
            throw new ArgumentException($"{key}: the options must be distinct and hold the recommended value.", nameof(options));
        }

        Options = options;
    }

    /// <inheritdoc />
    public IReadOnlyList<IMusicSettingOption> Options { get; }

    /// <inheritdoc />
    public override string Normalize(string? value) => value is not null && Options.Any(o => o.Value == value) ? value : Recommended;

    /// <inheritdoc />
    public override JsonNode Json(string? value) => JsonValue.Create(Normalize(value));

    /// <inheritdoc />
    public override T Accept<T>(IMusicSettingVisitor<T> visitor)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        return visitor.Choice(this);
    }
}
