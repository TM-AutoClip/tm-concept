using TMConcept.Core.Profiles;

namespace TMConcept.Core.Styles;

/// <summary>
/// <see cref="IStyleResolver"/>: the rules the static <see cref="VideoStyleRules"/> held until S1 (28 Nov 2026), unchanged, now one service.
/// </summary>
public sealed class StyleResolver : IStyleResolver
{
    /// <inheritdoc />
    public VideoPalette Palette(IIdentitySettings? style) =>
        style is { PaletteId: VideoPalettes.CustomId, CustomPalette: { } own } && PaletteDesigner.Check(own).Ok
            ? own
            : VideoStyleRules.FindPalette(style?.PaletteId) ?? VideoPalettes.All[0];

    /// <inheritdoc />
    public VideoFont Font(IIdentitySettings? style, string language)
    {
        var font = VideoStyleRules.FindFont(style?.FontId) ?? VideoStyleRules.FindFont(VideoFonts.DefaultId)!;
        return !font.Cyrillic && language == ContentLanguages.Russian ? VideoStyleRules.FindFont(VideoFonts.CyrillicFallbackId)! : font;
    }

    /// <inheritdoc />
    public bool FontMissing(IIdentitySettings? style) =>
        style?.FontId is { } id && id.StartsWith(SystemFonts.IdPrefix, StringComparison.Ordinal) && SystemFonts.Find(id) is null;

    /// <inheritdoc />
    public ClosingText? Closing(IIdentitySettings? style, string language)
    {
        if (style is null || style.Closing == ClosingPlacement.Off || VideoStyleRules.ClosingFor(language) is not { } table)
        {
            return null;
        }

        var line = table.Lines.FirstOrDefault(l => l.Phrase == style.ClosingPhrase) ?? table.Lines[0];
        var follow = VideoStyleRules.Wording(style.ClosingPlatform) == ClosingWording.Follow;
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
    public Speech.NarrationPacing Pacing(ITempoSettings? style) => Speech.NarrationTempos.Of(style?.Tempo ?? Speech.NarrationTempos.Default);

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

    /// <inheritdoc />
    public bool MusicOn(IMusicSettings? style) => style?.Music is { Source: not MusicSource.Off };
}
