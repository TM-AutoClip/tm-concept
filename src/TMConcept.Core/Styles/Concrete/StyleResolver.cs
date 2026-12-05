using TMConcept.Core.Profiles;

namespace TMConcept.Core.Styles;

/// <summary>
/// <see cref="IStyleResolver"/>: the rules the static <see cref="VideoStyleRules"/> held until S1 (28 Nov 2026), unchanged, now one service.
/// The narration's silences come from the tempo in effect (<see cref="Speech.ITempoCatalog"/>, S6).
/// </summary>
public sealed class StyleResolver(Speech.ITempoCatalog tempos, IStyleTypography typography) : IStyleResolver
{
    /// <inheritdoc />
    public VideoPalette Palette(IIdentitySettings? style) =>
        style is { PaletteId: VideoPalettes.CustomId, CustomPalette: { } own } && PaletteDesigner.Check(own).Ok
            ? own
            : VideoStyleRules.FindPalette(style?.PaletteId) ?? VideoPalettes.All[0];

    /// <inheritdoc />
    public VideoFont Font(IIdentitySettings? style, string language)
    {
        var font = typography.FindFont(style?.FontId) ?? typography.FindFont(VideoFonts.DefaultId)!;
        return ForLanguage(font, language);
    }

    /// <inheritdoc />
    public VideoFont CoverFont(string language) => ForLanguage(typography.FindFont(VideoFonts.CoverId)!, language);

    /// <inheritdoc />
    public bool FontMissing(IIdentitySettings? style) =>
        style?.FontId is { } id && id.StartsWith(SystemFonts.IdPrefix, StringComparison.Ordinal) && typography.FindFont(id) is null;

    /// <inheritdoc />
    public ClosingText? Closing(IIdentitySettings? style, string language)
    {
        if (style is null || style.Closing == ClosingPlacement.Off || VideoStyleRules.ClosingFor(language) is not { } table)
        {
            return null;
        }

        var line = table.Lines.FirstOrDefault(l => l.Phrase == style.ClosingPhrase) ?? table.Lines[0];
        var follow = typography.Wording(style.ClosingPlatform) == ClosingWording.Follow;
        return new ClosingText(follow ? line.Follow : line.Subscribe, follow ? table.FollowLabel : table.SubscribeLabel,
            Voice: style.Closing is ClosingPlacement.Voice or ClosingPlacement.Both,
            Screen: style.Closing is ClosingPlacement.Screen or ClosingPlacement.Both);
    }

    /// <inheritdoc />
    public bool ClosingMissing(IIdentitySettings? style, string language) =>
        style is not null && style.Closing != ClosingPlacement.Off && VideoStyleRules.ClosingFor(language) is null;

    /// <inheritdoc />
    public long EndHoldMs(IIdentitySettings? style, string language) =>
        Closing(style, language) is { Screen: true } ? (long)Math.Round(StyleLayout.EndCardSeconds * 1000) : 0;

    /// <inheritdoc />
    public Speech.NarrationPacing Pacing(ITempoSettings? style) => tempos.Of(style).Pacing;

    /// <inheritdoc />
    public bool SubtitlesOn(Videos.VideoOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return options.Settings?.Subtitles ?? options.Subtitles;
    }

    /// <inheritdoc />
    public bool ProgressBarOn(Videos.VideoOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return options.Settings?.ProgressBar ?? false;
    }

    // A font that cannot draw the language's script gives way to the one that can (one rule for the video's words and the cover's hook).
    private VideoFont ForLanguage(VideoFont font, string language) =>
        !font.Cyrillic && language == ContentLanguages.Russian ? typography.FindFont(VideoFonts.CyrillicFallbackId)! : font;
}
