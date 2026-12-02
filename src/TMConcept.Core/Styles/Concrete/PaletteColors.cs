using System.Globalization;
using System.Text.RegularExpressions;

namespace TMConcept.Core.Styles;

/// <summary>
/// Colour literals and palette tokens: reads a CSS colour literal (<c>#rgb</c>, <c>#rgba</c>, <c>#rrggbb</c>, <c>#rrggbbaa</c>,
/// <c>rgb()</c>, <c>rgba()</c>), gives a token's value and finds the nearest token of a colour. The style check uses it to replace a colour
/// outside the palette with its nearest token without a paid repair.
/// </summary>
public static partial class PaletteColors
{
    /// <summary>
    /// Each token's field of a palette (0.1.88 re-check: a table instead of a switch over the token names, so a new token is one row here and
    /// one in <see cref="PaletteTokens.All"/>).
    /// </summary>
    private static readonly Dictionary<string, Func<VideoPalette, string>> TokenValues = new(StringComparer.Ordinal)
    {
        [PaletteTokens.Background] = p => p.Background,
        [PaletteTokens.Surface] = p => p.Surface,
        [PaletteTokens.Accent] = p => p.Accent,
        [PaletteTokens.Accent2] = p => p.Accent2,
        [PaletteTokens.Text] = p => p.Text,
        [PaletteTokens.Muted] = p => p.Muted,
    };

    /// <summary>
    /// Reads a single colour literal (surrounding spaces allowed; case does not matter). <c>false</c> for anything else (named colours,
    /// <c>hsl()</c>, broken literals): those are left to the caller.
    /// </summary>
    public static bool TryParse(string? literal, out ColorValue color)
    {
        color = default;
        var text = literal?.Trim() ?? string.Empty;
        var hex = Hex().Match(text);
        if (hex.Success)
        {
            var digits = hex.Groups[1].Value;
            if (digits.Length is 3 or 4)
            {
                digits = string.Concat(digits.Select(c => new string(c, 2)));
            }

            var r = byte.Parse(digits.AsSpan(0, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            var g = byte.Parse(digits.AsSpan(2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            var b = byte.Parse(digits.AsSpan(4, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            var a = digits.Length == 8 ? byte.Parse(digits.AsSpan(6, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0 : 1.0;
            color = new ColorValue(r, g, b, a);
            return true;
        }

        var rgb = Rgb().Match(text);
        if (!rgb.Success)
        {
            return false;
        }

        var parts = rgb.Groups[1].Value.Split([',', ' ', '/'], StringSplitOptions.RemoveEmptyEntries);
        var slash = rgb.Groups[1].Value.Contains('/', StringComparison.Ordinal);
        var comma = rgb.Groups[1].Value.Contains(',', StringComparison.Ordinal);
        if (parts.Length is not (3 or 4) || (slash && comma) || (parts.Length == 4 && !slash && !comma))
        {
            return false;
        }

        if (!Channel(parts[0], out var red) || !Channel(parts[1], out var green) || !Channel(parts[2], out var blue))
        {
            return false;
        }

        var alpha = 1.0;
        if (parts.Length == 4 && !Alpha(parts[3], out alpha))
        {
            return false;
        }

        color = new ColorValue(red, green, blue, alpha);
        return true;
    }

    /// <summary>The #RRGGBB value of a token; throws <see cref="ArgumentException"/> for a name not in <see cref="PaletteTokens.All"/>.</summary>
    public static string Value(VideoPalette palette, string token)
    {
        ArgumentNullException.ThrowIfNull(palette);
        return token is not null && TokenValues.TryGetValue(token, out var value)
            ? value(palette)
            : throw new ArgumentException($"Unknown palette token '{token}'.", nameof(token));
    }

    /// <summary>The CSS custom property reference of a token (<c>var(--tm-accent)</c>).</summary>
    public static string CssVariable(string token)
    {
        if (!PaletteTokens.All.Contains(token, StringComparer.Ordinal))
        {
            throw new ArgumentException($"Unknown palette token '{token}'.", nameof(token));
        }

        return $"var({PaletteTokens.CssPrefix}{token})";
    }

    /// <summary>
    /// The token whose colour is nearest (perceptual "redmean" distance; opacity is not compared). Ties go to the token that comes first in
    /// <see cref="PaletteTokens.All"/>.
    /// </summary>
    public static string Nearest(VideoPalette palette, ColorValue color)
    {
        ArgumentNullException.ThrowIfNull(palette);
        var best = PaletteTokens.All[0];
        var bestDistance = double.MaxValue;
        foreach (var token in PaletteTokens.All)
        {
            var distance = Distance(color, Parse(Value(palette, token)));
            if (distance < bestDistance)
            {
                best = token;
                bestDistance = distance;
            }
        }

        return best;
    }

    /// <summary>The colour is exactly one of the palette's tokens (red, green and blue; opacity is not compared).</summary>
    public static bool InPalette(VideoPalette palette, ColorValue color)
    {
        ArgumentNullException.ThrowIfNull(palette);
        return PaletteTokens.All.Select(t => Parse(Value(palette, t))).Any(c => c.R == color.R && c.G == color.G && c.B == color.B);
    }

    /// <summary>Squared "redmean" distance of two colours (a cheap approximation of how different they look).</summary>
    public static double Distance(ColorValue first, ColorValue second)
    {
        var meanRed = (first.R + second.R) / 2.0;
        var dr = first.R - second.R;
        var dg = first.G - second.G;
        var db = first.B - second.B;
        return ((2 + (meanRed / 256)) * dr * dr) + (4 * dg * dg) + ((2 + ((255 - meanRed) / 256)) * db * db);
    }

    /// <summary>Relative luminance of a colour (WCAG 2: 0 = black, 1 = white).</summary>
    public static double Luminance(ColorValue color)
    {
        static double Linear(byte channel)
        {
            var c = channel / 255.0;
            return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        return (0.2126 * Linear(color.R)) + (0.7152 * Linear(color.G)) + (0.0722 * Linear(color.B));
    }

    /// <summary>Contrast ratio of two colours (WCAG 2: 1 to 21; body text wants 4.5, large text and shapes 3).</summary>
    public static double Contrast(ColorValue first, ColorValue second)
    {
        var a = Luminance(first);
        var b = Luminance(second);
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    /// <summary>Contrast ratio of two <c>#rrggbb</c> values; <see cref="ArgumentException"/> when one is not a colour.</summary>
    public static double Contrast(string first, string second) =>
        Contrast(TryParse(first, out var a) ? a : throw new ArgumentException($"'{first}' is not a colour.", nameof(first)),
            TryParse(second, out var b) ? b : throw new ArgumentException($"'{second}' is not a colour.", nameof(second)));

    /// <summary>
    /// The colour that stands out against <paramref name="hex"/>: black for a light colour, white for a dark one (whichever contrasts more).
    /// The outline and shadow of readable text (<see cref="VideoStyle.ReadableText"/>).
    /// </summary>
    public static string Opposite(string hex)
    {
        var color = TryParse(hex, out var value) ? value : throw new ArgumentException($"'{hex}' is not a colour.", nameof(hex));
        var black = new ColorValue(0, 0, 0, 1);
        var white = new ColorValue(255, 255, 255, 1);
        return Contrast(color, black) >= Contrast(color, white) ? "#000000" : "#FFFFFF";
    }

    private static ColorValue Parse(string hex) =>
        TryParse(hex, out var color) ? color : throw new InvalidOperationException($"Palette colour '{hex}' is not a colour.");

    private static bool Channel(string part, out byte value)
    {
        value = 0;
        if (part.EndsWith('%'))
        {
            if (!double.TryParse(part[..^1], NumberStyles.Float, CultureInfo.InvariantCulture, out var percent) || percent is < 0 or > 100)
            {
                return false;
            }

            value = (byte)Math.Round(percent * 255 / 100, MidpointRounding.AwayFromZero);
            return true;
        }

        if (!double.TryParse(part, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) || number is < 0 or > 255)
        {
            return false;
        }

        value = (byte)Math.Round(number, MidpointRounding.AwayFromZero);
        return true;
    }

    private static bool Alpha(string part, out double value)
    {
        value = 1;
        var percent = part.EndsWith('%');
        if (!double.TryParse(percent ? part[..^1] : part, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
        {
            return false;
        }

        value = percent ? number / 100 : number;
        return value is >= 0 and <= 1;
    }

    [GeneratedRegex(@"^#([0-9a-fA-F]{3}|[0-9a-fA-F]{4}|[0-9a-fA-F]{6}|[0-9a-fA-F]{8})$")]
    private static partial Regex Hex();

    [GeneratedRegex(@"^rgba?\(\s*([0-9.%,/\s]+?)\s*\)$", RegexOptions.IgnoreCase)]
    private static partial Regex Rgb();
}
