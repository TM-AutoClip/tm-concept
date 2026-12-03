using System.Globalization;
using System.Text.Json.Nodes;

namespace TMConcept.Core.Music;

/// <summary>
/// A number setting (music 1): a value outside <see cref="Min"/>–<see cref="Max"/> is moved to the nearest end, a value that is not a number
/// becomes the recommended one; it is written with <see cref="Decimals"/> places, invariant (a dot), whatever the interface's culture.
/// </summary>
public sealed class NumberMusicSetting : MusicSettingBase, INumberMusicSetting
{
    /// <summary>A number setting; <paramref name="recommended"/> must lie in the range (a declaration mistake is an error at once).</summary>
    public NumberMusicSetting(string key, string textKey, double min, double max, double step, int decimals, double recommended, string unit)
        : base(key, textKey, unit, Text(recommended, decimals))
    {
        if (!(min <= recommended && recommended <= max) || step <= 0 || decimals < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(recommended), recommended, $"{key}: the recommended value must lie in {min}–{max} with a positive step.");
        }

        Min = min;
        Max = max;
        Step = step;
        Decimals = decimals;
    }

    /// <inheritdoc />
    public double Min { get; }

    /// <inheritdoc />
    public double Max { get; }

    /// <inheritdoc />
    public double Step { get; }

    /// <inheritdoc />
    public int Decimals { get; }

    /// <inheritdoc />
    public override string Normalize(string? value) =>
        double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) && double.IsFinite(number)
            ? Text(Math.Clamp(Math.Round(number, Decimals, MidpointRounding.AwayFromZero), Min, Max), Decimals)
            : Recommended;

    /// <inheritdoc />
    public override JsonNode Json(string? value) => JsonValue.Create(double.Parse(Normalize(value), NumberStyles.Float, CultureInfo.InvariantCulture));

    /// <inheritdoc />
    public override T Accept<T>(IMusicSettingVisitor<T> visitor)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        return visitor.Number(this);
    }

    private static string Text(double value, int decimals) => value.ToString("F" + decimals.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
}
