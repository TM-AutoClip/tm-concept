namespace TMConcept.Core.Frames;

/// <summary>
/// The band at the bottom of a picture that two subtitle lines really take (0.1.71, report "concept-konu-istem-yatay" §5.2 C). A pure
/// helper of the overlay's own numbers (<see cref="Styles.IStyleOverlay"/>: 12 % margin from the bottom, text 5.5 % of the shorter side);
/// in a tall video it stays <see cref="Styles.StyleLayout.SubtitleBottom"/> (0.22), in a wide one the text is as large in pixels but the
/// height is smaller, so the lines reach about 29 % up and the fixed 22 % let a scene's text run under them.
/// </summary>
public static class SubtitleBand
{
    /// <summary>
    /// The bottom share two subtitle lines take in a <paramref name="width"/>×<paramref name="height"/> picture: the margin, two lines at
    /// 1.25 line height and half a line for the outline or the box, rounded up to whole percents, never below
    /// <see cref="Styles.StyleLayout.SubtitleBottom"/>.
    /// </summary>
    public static double Bottom(int width, int height)
    {
        if (width < 1 || height < 1)
        {
            return Styles.StyleLayout.SubtitleBottom;
        }

        var size = Subtitles.SubtitleBuilder.FontSize(width, height);
        var used = Math.Round(height * 0.12) + (2 * size * 1.25) + (size * 0.5);
        return Math.Max(Styles.StyleLayout.SubtitleBottom, Math.Ceiling(used / height * 100) / 100);
    }

    /// <summary>
    /// The lowest y (fraction of the height) of a planned box or text point with subtitles on: above <see cref="Bottom"/>, down to a whole
    /// 0.05, never lower than <see cref="Plans.PlanLimits.SubtitleTop"/>; a tall video keeps 0.75, a wide one gets 0.7.
    /// </summary>
    public static double TextTop(int width, int height)
    {
        var free = 1 - Bottom(width, height);
        return Math.Min(Plans.PlanLimits.SubtitleTop, Math.Floor((free + 1e-9) * 20) / 20);
    }
}
